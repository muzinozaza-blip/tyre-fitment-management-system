using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/[controller]")]
public class AdminController : ControllerBase
{
    private readonly TfcDbContext _db;
    private readonly IConfiguration _config;
    public AdminController(TfcDbContext db, IConfiguration config) { _db = db; _config = config; }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var customerIds = await scope.CustomerIdsAsync(_db);
        var requests = scope.Only(_db.ServiceRequests);
        return Ok(new
        {
            customers = customerIds == null ? await _db.Customers.CountAsync() : customerIds.Count,
            staff = await scope.Only(_db.Technicians).CountAsync() + await scope.Only(_db.Managers).CountAsync(),
            services = scope.SeesAll ? await _db.Services.CountAsync() : await scope.Only(_db.TyreFitmentCentresServices).CountAsync(),
            requests = await requests.CountAsync(),
            tyres = await scope.Only(_db.TyreFitmentCentresTyres).SumAsync(x => (int?)(x.StockQuantity ?? 0)) ?? 0,
            pendingRequests = await requests.CountAsync(x => x.Status != null &&
                (x.Status.StatusName == "Pending" || x.Status.StatusName == "Pending Request"))
        });
    }

    [HttpGet("staff")]
    public async Task<IActionResult> Staff()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var technicians = await scope.Only(_db.Technicians)
            .Select(x => new StaffListItem
            {
                Id = x.TechnicianId, PersonId = x.PersonId, Role = "Staff",
                FirstName = x.Person != null ? x.Person.FirstName : null,
                LastName = x.Person != null ? x.Person.LastName : null,
                Email = x.Person != null ? x.Person.Email : null,
                Username = x.Person != null ? x.Person.Username : null
            }).ToListAsync();

        var managers = await scope.Only(_db.Managers)
            .Select(x => new StaffListItem
            {
                Id = x.ManagerId, PersonId = x.PersonId, Role = "Manager",
                FirstName = x.Person != null ? x.Person.FirstName : null,
                LastName = x.Person != null ? x.Person.LastName : null,
                Email = x.Person != null ? x.Person.Email : null,
                Username = x.Person != null ? x.Person.Username : null
            }).ToListAsync();

        return Ok(technicians.Concat(managers).OrderBy(x => x.LastName).ThenBy(x => x.FirstName));
    }

    [HttpPost("staff")]
    public async Task<IActionResult> CreateStaff([FromBody] StaffCreateRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.FirstName))
            return BadRequest(new { message = "First name and username are required." });

        var username = request.Username.Trim();
        if (await _db.Persons.AnyAsync(x => x.Username == username))
            return Conflict(new { message = "That username already exists." });

        var password = string.IsNullOrWhiteSpace(request.Password) ? _config["Seed:DefaultPassword"] : request.Password;
        if (string.IsNullOrWhiteSpace(password))
            return BadRequest(new { message = "A password is required (no default password is configured on the server)." });

        var scope = await CentreScope.ForAsync(_db, User);
        if (!scope.SeesAll)
        {
            if (!scope.TfcId.HasValue) return BadRequest(new { message = "Your admin account is not assigned to a centre." });
            request.TfcId = scope.TfcId; // new staff always join the admin's own centre
        }

        string role = request.Role?.Equals("Manager", StringComparison.OrdinalIgnoreCase) == true ? "Manager" : "Staff";
        if (request.TfcId.HasValue && !await _db.TyreFitmentCentres.AnyAsync(x => x.TfcId == request.TfcId.Value))
            return BadRequest(new { message = "The selected tyre fitment centre does not exist." });

        var person = new Person
        {
            FirstName = request.FirstName.Trim(), LastName = request.LastName?.Trim(),
            Email = request.Email?.Trim(), Username = username,
            IdNo = request.IdNo?.Trim(), Street = request.Street?.Trim()
        };

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            _db.Persons.Add(person);
            await _db.SaveChangesAsync();

            if (role == "Manager") _db.Managers.Add(new Manager { PersonId = person.PersonId, TfcId = request.TfcId });
            else _db.Technicians.Add(new Technician { PersonId = person.PersonId, TfcId = request.TfcId });

            _db.AuthUsers.Add(new AuthUser
            {
                PersonId = person.PersonId,
                PasswordHash = PasswordHelper.Hash(password),
                Role = role,
                IsActive = true
            });
            await _db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }

        return Ok(new { personId = person.PersonId, role, message = "Staff member created." });
    }

    [HttpGet("services")]
    public async Task<IActionResult> Services()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var all = scope.SeesAll;
        var t = scope.TfcId;
        var services = _db.Services.AsQueryable();
        if (!all) services = services.Where(x => x.TyreFitmentCentresServices.Any(c => c.TfcId == t));
        return Ok(await services.Select(x => new
        {
            serviceId = x.ServiceId, serviceName = x.ServiceName,
            description = x.ServiceDescription, imageUrl = x.ImageUrl,
            centres = x.TyreFitmentCentresServices.Where(c => all || c.TfcId == t).Select(c => new { c.TfcsId, c.TfcId, c.ServicePrice })
        }).ToListAsync());
    }

    [HttpPost("services")]
    public async Task<IActionResult> CreateService([FromBody] ServiceRequestDto request)
    {
        if (string.IsNullOrWhiteSpace(request.ServiceName)) return BadRequest(new { message = "Service name is required." });
        if (request.TfcId.HasValue && !await _db.TyreFitmentCentres.AnyAsync(x => x.TfcId == request.TfcId.Value))
            return BadRequest(new { message = "The selected tyre fitment centre does not exist." });
        if (request.Price.HasValue && request.Price.Value < 0)
            return BadRequest(new { message = "Price cannot be negative." });

        var scope = await CentreScope.ForAsync(_db, User);
        if (!scope.SeesAll)
        {
            if (!scope.TfcId.HasValue) return BadRequest(new { message = "Your admin account is not assigned to a centre." });
            request.TfcId = scope.TfcId; // services are always added to the admin's own centre
        }

        var service = new Service { ServiceName = request.ServiceName.Trim(), ServiceDescription = request.Description?.Trim(), ImageUrl = request.ImageUrl?.Trim() };
        _db.Services.Add(service);
        await _db.SaveChangesAsync();

        if (request.TfcId.HasValue)
        {
            _db.TyreFitmentCentresServices.Add(new TyreFitmentCentresService { ServiceId = service.ServiceId, TfcId = request.TfcId, ServicePrice = request.Price });
            await _db.SaveChangesAsync();
        }
        return Ok(new { serviceId = service.ServiceId, message = "Service created." });
    }

    [HttpGet("requests")]
    public async Task<IActionResult> Requests()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var data = await scope.Only(_db.ServiceRequests)
            .Include(x => x.Status).Include(x => x.TfcService).ThenInclude(x => x!.Service)
            .Include(x => x.Tyre).ThenInclude(x => x!.TyreBrand)
            .Select(x => new
            {
                requestId = x.RequestId, requestDate = x.RequestDate, totalPrice = x.TotalPrice,
                note = x.Note, status = x.Status != null ? x.Status.StatusName : null,
                service = x.TfcService != null && x.TfcService.Service != null ? x.TfcService.Service.ServiceName : null,
                tyre = x.Tyre != null ? (x.Tyre.CustomBrand ?? (x.Tyre.TyreBrand != null ? x.Tyre.TyreBrand.TyreBrandName : null)) : null
            }).OrderByDescending(x => x.requestDate).ToListAsync();
        return Ok(data);
    }

    [HttpPut("requests/{id}/status")]
    public async Task<IActionResult> UpdateRequestStatus(int id, [FromBody] StatusUpdateRequest request)
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var item = await scope.Only(_db.ServiceRequests).FirstOrDefaultAsync(r => r.RequestId == id);
        if (item == null) return NotFound(new { message = "Service request not found." });
        var statusName = request.Status?.Trim();
        if (string.IsNullOrWhiteSpace(statusName)) return BadRequest(new { message = "Status is required." });
        var status = await _db.Statuses.FirstOrDefaultAsync(x => x.StatusName == statusName);
        if (status == null) return BadRequest(new { message = "That status does not exist in the database." });
        item.StatusId = status.StatusId;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Request status updated." });
    }

    [HttpGet("stock")]
    public async Task<IActionResult> Stock()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var data = await scope.Only(_db.TyreFitmentCentresTyres)
            .Include(x => x.Tyre).ThenInclude(x => x!.TyreBrand)
            .Include(x => x.Tyre).ThenInclude(x => x!.TyreSize)
            .Select(x => new
            {
                id = x.Ttid, tyreId = x.TyreId, stockQuantity = x.StockQuantity, unitPrice = x.UnitPrice,
                centre = x.Tfc != null ? x.Tfc.Name : null,
                type = x.Tyre != null && x.Tyre.TyreType != null ? x.Tyre.TyreType.TyreTypeName : null,
                brand = x.Tyre != null ? (x.Tyre.CustomBrand ?? (x.Tyre.TyreBrand != null ? x.Tyre.TyreBrand.TyreBrandName : null)) : null,
                size = x.Tyre != null && x.Tyre.TyreSize != null ? x.Tyre.TyreSize.TyreSizeDesc : null,
                status = x.Tyre != null ? x.Tyre.Status : null
            }).ToListAsync();
        return Ok(data);
    }

    [HttpPut("stock/{id}")]
    public async Task<IActionResult> UpdateStock(int id, [FromBody] StockUpdateRequest request)
    {
        var scope = await CentreScope.ForAsync(_db, User);
        var item = await scope.Only(_db.TyreFitmentCentresTyres).FirstOrDefaultAsync(x => x.Ttid == id);
        if (item == null) return NotFound(new { message = "Stock item not found." });
        if (request.StockQuantity.HasValue && request.StockQuantity.Value < 0)
            return BadRequest(new { message = "Stock quantity cannot be negative." });
        if (request.UnitPrice.HasValue && request.UnitPrice.Value < 0)
            return BadRequest(new { message = "Unit price cannot be negative." });
        item.StockQuantity = request.StockQuantity;
        item.UnitPrice = request.UnitPrice;
        await _db.SaveChangesAsync();
        return Ok(new { message = "Stock updated." });
    }

    [HttpGet("stock-lookups")]
    public async Task<IActionResult> StockLookups() => Ok(new
    {
        brands = await _db.TyreBrands.OrderBy(x => x.TyreBrandName).Select(x => new { id = x.Tbid, name = x.TyreBrandName }).ToListAsync(),
        sizes = await _db.TyreSizes.OrderBy(x => x.TyreSizeDesc).Select(x => new { id = x.Tsid, name = x.TyreSizeDesc }).ToListAsync(),
        types = await _db.TyreTypes.OrderBy(x => x.TyreTypeName).Select(x => new { id = x.Ttid, name = x.TyreTypeName }).ToListAsync()
    });

    [HttpPost("stock")]
    public async Task<IActionResult> CreateStock([FromBody] StockCreateRequest request)
    {
        var scope = await CentreScope.ForAsync(_db, User);
        if (!scope.SeesAll)
        {
            if (!scope.TfcId.HasValue) return BadRequest(new { message = "Your admin account is not assigned to a centre." });
            request.TfcId = scope.TfcId; // stock is always added to the admin's own centre
        }
        if (!request.TfcId.HasValue || !await _db.TyreFitmentCentres.AnyAsync(x => x.TfcId == request.TfcId.Value))
            return BadRequest(new { message = "Please select a valid fitment centre." });
        if (!request.TyreBrandId.HasValue || !await _db.TyreBrands.AnyAsync(x => x.Tbid == request.TyreBrandId.Value))
            return BadRequest(new { message = "Please select a tyre brand." });
        if (!request.TyreSizeId.HasValue || !await _db.TyreSizes.AnyAsync(x => x.Tsid == request.TyreSizeId.Value))
            return BadRequest(new { message = "Please select a tyre size." });
        if (!request.TyreTypeId.HasValue || !await _db.TyreTypes.AnyAsync(x => x.Ttid == request.TyreTypeId.Value))
            return BadRequest(new { message = "Please select a tyre type." });
        if (!request.StockQuantity.HasValue || request.StockQuantity.Value < 0)
            return BadRequest(new { message = "Enter a stock quantity of 0 or more." });
        if (!request.UnitPrice.HasValue || request.UnitPrice.Value < 0)
            return BadRequest(new { message = "Enter a unit price of 0 or more." });

        // Re-use the catalogue tyre (not owned by a customer) if this brand/size/type already exists.
        var tyre = await _db.Tyres.FirstOrDefaultAsync(t => t.CustomerId == null &&
            t.TyreBrandId == request.TyreBrandId && t.TyreSizeId == request.TyreSizeId && t.TyreTypeId == request.TyreTypeId);
        if (tyre == null)
        {
            tyre = new Tyre
            {
                TyreBrandId = request.TyreBrandId, TyreSizeId = request.TyreSizeId,
                TyreTypeId = request.TyreTypeId, Status = "In Stock"
            };
            _db.Tyres.Add(tyre);
            await _db.SaveChangesAsync();
        }

        var row = await _db.TyreFitmentCentresTyres.FirstOrDefaultAsync(x => x.TfcId == request.TfcId && x.TyreId == tyre.TyreId);
        if (row != null)
        {
            row.StockQuantity = (row.StockQuantity ?? 0) + request.StockQuantity.Value;
            row.UnitPrice = request.UnitPrice;
        }
        else
        {
            _db.TyreFitmentCentresTyres.Add(new TyreFitmentCentresTyre
            {
                TfcId = request.TfcId, TyreId = tyre.TyreId,
                StockQuantity = request.StockQuantity, UnitPrice = request.UnitPrice
            });
        }
        await _db.SaveChangesAsync();
        return Ok(new { message = row != null ? "Existing stock updated." : "Stock added." });
    }

    [HttpGet("statuses")]
    public async Task<IActionResult> Statuses() => Ok(await _db.Statuses.Select(x => new { x.StatusId, x.StatusName }).ToListAsync());

    [HttpGet("centres")]
    public async Task<IActionResult> Centres()
    {
        var scope = await CentreScope.ForAsync(_db, User);
        return Ok(await scope.Only(_db.TyreFitmentCentres).Select(x => new { x.TfcId, x.Name }).ToListAsync());
    }
}

public class StaffListItem
{
    public int Id { get; set; }
    public int? PersonId { get; set; }
    public string Role { get; set; } = "";
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string? Username { get; set; }
}

public class StaffCreateRequest
{
    public string FirstName { get; set; } = ""; public string? LastName { get; set; }
    public string? Email { get; set; } public string Username { get; set; } = "";
    public string? IdNo { get; set; } public string? Street { get; set; }
    public string? Role { get; set; } public string? Password { get; set; } public int? TfcId { get; set; }
}
public class ServiceRequestDto { public string ServiceName { get; set; } = ""; public string? Description { get; set; } public string? ImageUrl { get; set; } public decimal? Price { get; set; } public int? TfcId { get; set; } }
public class StatusUpdateRequest { public string Status { get; set; } = ""; }
public class StockCreateRequest { public int? TfcId { get; set; } public int? TyreBrandId { get; set; } public int? TyreSizeId { get; set; } public int? TyreTypeId { get; set; } public int? StockQuantity { get; set; } public decimal? UnitPrice { get; set; } }
public class StockUpdateRequest { public int? StockQuantity { get; set; } public decimal? UnitPrice { get; set; } }
