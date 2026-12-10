using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

/// <summary>Proof-of-payment uploads: customers upload, managers/admins view and review.</summary>
[ApiController]
[Authorize]
[Route("api/[controller]")]
public class PaymentsController : ControllerBase
{
    private const int MaxBytes = 5 * 1024 * 1024;
    private const int MaxProofsPerRequest = 5;
    private readonly TfcDbContext _db;
    private readonly ILogger<PaymentsController> _logger;
    public PaymentsController(TfcDbContext db, ILogger<PaymentsController> logger) { _db = db; _logger = logger; }

    // PaymentSchema is not part of this project. The PaymentProofs table must
    // already exist in the database; this avoids a compile-time reference to it.
    private Task<IActionResult?> EnsureStorage()
        => Task.FromResult<IActionResult?>(null);

    private int? PersonId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private async Task<int?> CurrentCustomerId()
    {
        var pid = PersonId;
        if (pid == null) return null;
        return await _db.Customers.Where(c => c.PersonId == pid).Select(c => (int?)c.CustomerId).FirstOrDefaultAsync();
    }

    // Decide the real file type from the first bytes, never from what the browser claims.
    private static string? DetectType(byte[] b)
    {
        if (b.Length > 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46) return "application/pdf";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return "image/png";
        if (b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        return null;
    }

    [HttpPost("upload")]
    [Authorize(Roles = "Customer")]
    [RequestSizeLimit(6 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] PaymentUploadForm form)
    {
        var storage = await EnsureStorage();
        if (storage != null) return storage;
        var customerId = await CurrentCustomerId();
        if (customerId == null) return Unauthorized();

        var file = form.File;
        if (file == null || file.Length == 0) return BadRequest(new { message = "Please choose a file to upload." });
        if (file.Length > MaxBytes) return BadRequest(new { message = "The file is too large. Maximum size is 5 MB." });

        var tag = $"[CUSTOMER:{customerId}]";
        var owns = await _db.ServiceRequests.AnyAsync(r => r.RequestId == form.RequestId && r.Note != null && r.Note.StartsWith(tag));
        if (!owns) return BadRequest(new { message = "Please choose one of your own service requests." });

        if (await _db.PaymentProofs.CountAsync(p => p.RequestId == form.RequestId) >= MaxProofsPerRequest)
            return BadRequest(new { message = "You have reached the upload limit for this request." });

        byte[] data;
        using (var ms = new MemoryStream())
        {
            await file.CopyToAsync(ms);
            data = ms.ToArray();
        }

        var type = DetectType(data);
        if (type == null) return BadRequest(new { message = "Only PDF, JPG or PNG files are accepted." });

        var name = Path.GetFileName(file.FileName ?? "proof");
        if (name.Length > 200) name = name[^200..];
        var reference = form.Reference?.Trim();
        if (reference != null && reference.Length > 100) reference = reference[..100];

        _db.PaymentProofs.Add(new PaymentProof
        {
            RequestId = form.RequestId,
            CustomerId = customerId,
            FileName = name,
            ContentType = type,
            FileSize = data.Length,
            FileData = data,
            Reference = reference,
            UploadedAt = DateTime.Now,
            ReviewStatus = "Pending"
        });
        try { await _db.SaveChangesAsync(); }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving payment proof failed for request {RequestId}.", form.RequestId);
            return StatusCode(500, new { message = "Could not save the file. Please try again, or contact the administrator." });
        }
        return Ok(new { message = "Proof of payment uploaded. The manager will review it." });
    }

    [HttpGet("mine")]
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> Mine()
    {
        var storage = await EnsureStorage();
        if (storage != null) return storage;
        var customerId = await CurrentCustomerId();
        if (customerId == null) return Unauthorized();
        return Ok(await _db.PaymentProofs
            .Where(p => p.CustomerId == customerId)
            .OrderByDescending(p => p.UploadedAt)
            .Select(p => new
            {
                proofId = p.ProofId, requestId = p.RequestId, fileName = p.FileName, fileSize = p.FileSize,
                reference = p.Reference, uploadedAt = p.UploadedAt, reviewStatus = p.ReviewStatus
            }).ToListAsync());
    }

    [HttpGet]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> All()
    {
        var storage = await EnsureStorage();
        if (storage != null) return storage;
        var scope = await CentreScope.ForAsync(_db, User);
        var rows = await scope.OnlyProofs(_db)
            .OrderByDescending(p => p.UploadedAt)
            .Select(p => new
            {
                proofId = p.ProofId, requestId = p.RequestId, customerId = p.CustomerId,
                fileName = p.FileName, contentType = p.ContentType, fileSize = p.FileSize,
                reference = p.Reference, uploadedAt = p.UploadedAt, reviewStatus = p.ReviewStatus,
                service = _db.ServiceRequests.Where(r => r.RequestId == p.RequestId)
                    .Select(r => r.TfcService != null && r.TfcService.Service != null ? r.TfcService.Service.ServiceName : null)
                    .FirstOrDefault()
            }).ToListAsync();

        var ids = rows.Where(r => r.customerId.HasValue).Select(r => r.customerId!.Value).Distinct().ToList();
        var customers = await _db.Customers
            .Where(c => ids.Contains(c.CustomerId))
            .Select(c => new { c.CustomerId, c.Person.FirstName, c.Person.LastName })
            .ToDictionaryAsync(c => c.CustomerId);

        return Ok(rows.Select(r =>
        {
            customers.TryGetValue(r.customerId ?? -1, out var c);
            return new
            {
                r.proofId, r.requestId, r.fileName, r.contentType, r.fileSize, r.reference,
                r.uploadedAt, r.reviewStatus, r.service,
                customer = c == null ? null : $"{c.FirstName} {c.LastName}".Trim()
            };
        }));
    }

    [HttpGet("{id:int}/file")]
    public async Task<IActionResult> GetFile(int id)
    {
        var proof = await _db.PaymentProofs.FirstOrDefaultAsync(p => p.ProofId == id);
        if (proof == null) return NotFound(new { message = "File not found." });

        var isStaff = User.IsInRole("Manager") || User.IsInRole("Admin");
        if (isStaff)
        {
            var scope = await CentreScope.ForAsync(_db, User);
            if (!await scope.OnlyProofs(_db).AnyAsync(p => p.ProofId == id))
                return NotFound(new { message = "File not found." });
        }
        else
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null || proof.CustomerId != customerId) return Forbid();
        }

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Content-Security-Policy"] = "default-src 'none'; img-src 'self' data:; style-src 'unsafe-inline'; sandbox";
        return File(proof.FileData, proof.ContentType);
    }

    [HttpPut("{id:int}/review")]
    [Authorize(Roles = "Manager,Admin")]
    public async Task<IActionResult> Review(int id, [FromBody] PaymentReviewRequest request)
    {
        var status = request.Status?.Trim();
        if (!string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Status must be Approved or Rejected." });

        var scope = await CentreScope.ForAsync(_db, User);
        var proof = await scope.OnlyProofs(_db).FirstOrDefaultAsync(p => p.ProofId == id);
        if (proof == null) return NotFound(new { message = "Proof not found." });

        proof.ReviewStatus = status.Equals("Approved", StringComparison.OrdinalIgnoreCase) ? "Approved" : "Rejected";
        proof.ReviewedBy = PersonId;
        proof.ReviewedAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Payment proof " + proof.ReviewStatus.ToLower() + "." });
    }
}

public class PaymentUploadForm
{
    public int RequestId { get; set; }
    public string? Reference { get; set; }
    public IFormFile? File { get; set; }
}

public class PaymentReviewRequest { public string? Status { get; set; } }
