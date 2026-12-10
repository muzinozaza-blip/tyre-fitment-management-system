using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

/// <summary>Manager workspace: own profile, read-only stock, and assigning technicians to service requests.</summary>
[ApiController]
[Authorize(Roles = "Manager")]
[Route("api/[controller]")]
public class ManagerController : ControllerBase
{
    private readonly TfcDbContext _db;
    public ManagerController(TfcDbContext db) { _db = db; }

    private int? PersonId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    // ---------- Profile ----------
    [HttpGet("profile")]
    public async Task<IActionResult> GetProfile()
    {
        var pid = PersonId;
        var data = await _db.Managers
            .Where(m => m.PersonId == pid)
            .Select(m => new
            {
                firstName = m.Person!.FirstName, lastName = m.Person.LastName, email = m.Person.Email,
                idNo = m.Person.IdNo, street = m.Person.Street, username = m.Person.Username,
                centre = m.Tfc != null ? m.Tfc.Name : null
            }).FirstOrDefaultAsync();
        return data == null ? NotFound(new { message = "Manager profile not found." }) : Ok(data);
    }

    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] ManagerProfileRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            return BadRequest(new { message = "First name is required." });
        var pid = PersonId;
        var isManager = await _db.Managers.AnyAsync(m => m.PersonId == pid);
        if (!isManager) return NotFound(new { message = "Manager profile not found." });
        var person = await _db.Persons.FindAsync(pid);
        if (person == null) return NotFound(new { message = "Profile not found." });

        person.FirstName = request.FirstName.Trim();
        person.LastName = request.LastName?.Trim();
        person.Email = request.Email?.Trim();
        person.IdNo = request.IdNo?.Trim();
        person.Street = request.Street?.Trim();
        await _db.SaveChangesAsync();
        return Ok(new { message = "Profile updated." });
    }

    // ---------- Stock (read only) ----------
    [HttpGet("stock")]
    public async Task<IActionResult> Stock()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        return Ok(await scope.Only(_db.TyreFitmentCentresTyres).Select(x => new
        {
            id = x.Ttid,
            centre = x.Tfc != null ? x.Tfc.Name : null,
            brand = x.Tyre != null ? (x.Tyre.CustomBrand ?? (x.Tyre.TyreBrand != null ? x.Tyre.TyreBrand.TyreBrandName : null)) : null,
            size = x.Tyre != null && x.Tyre.TyreSize != null ? x.Tyre.TyreSize.TyreSizeDesc : null,
            type = x.Tyre != null && x.Tyre.TyreType != null ? x.Tyre.TyreType.TyreTypeName : null,
            stockQuantity = x.StockQuantity,
            unitPrice = x.UnitPrice
        }).ToListAsync());
    }

    // ---------- Requests + technician assignment ----------
    [HttpGet("requests")]
    public async Task<IActionResult> Requests()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var rows = await scope.Only(_db.ServiceRequests)
            .OrderByDescending(x => x.RequestDate)
            .Select(x => new
            {
                requestId = x.RequestId,
                requestDate = x.RequestDate,
                note = x.Note,
                totalPrice = x.TotalPrice,
                status = x.Status != null ? x.Status.StatusName : "Pending",
                service = x.TfcService != null && x.TfcService.Service != null ? x.TfcService.Service.ServiceName : null,
                tfcId = x.TfcService != null ? x.TfcService.TfcId : null,
                centre = x.TfcService != null && x.TfcService.Tfc != null ? x.TfcService.Tfc.Name : null,
                technicianId = x.Tasks.OrderByDescending(t => t.TaskId)
                    .Select(t => t.TechService != null ? t.TechService.TechnicianId : null).FirstOrDefault(),
                technician = x.Tasks.OrderByDescending(t => t.TaskId)
                    .Select(t => t.TechService != null && t.TechService.Technician != null && t.TechService.Technician.Person != null
                        ? t.TechService.Technician.Person.FirstName + " " + t.TechService.Technician.Person.LastName : null)
                    .FirstOrDefault(),
                proofs = _db.PaymentProofs.Count(p => p.RequestId == x.RequestId)
            }).ToListAsync();

        var ids = rows.Select(r => RequestNoteHelper.ParseCustomerId(r.note)).Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToList();
        var customers = await _db.Customers
            .Where(c => ids.Contains(c.CustomerId))
            .Select(c => new { c.CustomerId, c.Person.FirstName, c.Person.LastName })
            .ToDictionaryAsync(c => c.CustomerId);

        return Ok(rows.Select(r =>
        {
            var cid = RequestNoteHelper.ParseCustomerId(r.note);
            customers.TryGetValue(cid ?? -1, out var c);
            return new
            {
                r.requestId, r.requestDate, r.status, r.service, r.tfcId, r.centre, r.totalPrice,
                r.technicianId, r.technician, r.proofs,
                customer = c == null ? null : $"{c.FirstName} {c.LastName}".Trim(),
                message = RequestNoteHelper.CleanNote(r.note)
            };
        }));
    }

    [HttpGet("technicians")]
    public async Task<IActionResult> Technicians()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        return Ok(await scope.Only(_db.Technicians).Select(t => new
        {
            technicianId = t.TechnicianId,
            tfcId = t.TfcId,
            name = t.Person != null ? (t.Person.FirstName + " " + t.Person.LastName) : ("Technician " + t.TechnicianId)
        }).OrderBy(t => t.name).ToListAsync());
    }

    [HttpPost("requests/{id:int}/assign")]
    public async Task<IActionResult> Assign(int id, [FromBody] AssignTechnicianRequest request)
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var req = await scope.Only(_db.ServiceRequests).FirstOrDefaultAsync(r => r.RequestId == id);
        if (req == null) return NotFound(new { message = "Service request not found." });
        if (req.TfcServiceId == null) return BadRequest(new { message = "This request has no service to assign." });

        var tech = await scope.Only(_db.Technicians).FirstOrDefaultAsync(t => t.TechnicianId == request.TechnicianId);
        if (tech == null) return BadRequest(new { message = "Technician not found at your centre." });

        // Technicians_Services links a technician to a centre service; create the link if it does not exist yet.
        var link = await _db.TechniciansServices.FirstOrDefaultAsync(x =>
            x.TechnicianId == tech.TechnicianId && x.TfcServiceId == req.TfcServiceId);
        if (link == null)
        {
            link = new TechniciansService { TechnicianId = tech.TechnicianId, TfcServiceId = req.TfcServiceId };
            _db.TechniciansServices.Add(link);
            await _db.SaveChangesAsync();
        }

        var note = request.Note?.Trim();
        if (note != null && note.Length > 200) note = note[..200];

        var task = await _db.Tasks.Where(t => t.RequestId == id).OrderByDescending(t => t.TaskId).FirstOrDefaultAsync();
        if (task == null)
        {
            _db.Tasks.Add(new TFC.API.Models.Task { RequestId = id, TechServiceId = link.Tsid, StartDate = DateTime.Now, Note = note });
        }
        else
        {
            task.TechServiceId = link.Tsid;
            if (!string.IsNullOrWhiteSpace(note)) task.Note = note;
        }

        // Move a brand-new request to "Assigned" (status exists in the seed data).
        var current = await _db.Statuses.Where(s => s.StatusId == req.StatusId).Select(s => s.StatusName).FirstOrDefaultAsync();
        if (current == null || current.Equals("Pending", StringComparison.OrdinalIgnoreCase))
        {
            var assigned = await _db.Statuses.FirstOrDefaultAsync(s => s.StatusName == "Assigned");
            if (assigned != null) req.StatusId = assigned.StatusId;
        }

        await _db.SaveChangesAsync();
        return Ok(new { message = "Technician assigned." });
    }
}

public class ManagerProfileRequest
{
    public string FirstName { get; set; } = "";
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? IdNo { get; set; }
    public string? Street { get; set; }
}

public class AssignTechnicianRequest
{
    public int TechnicianId { get; set; }
    public string? Note { get; set; }
}
