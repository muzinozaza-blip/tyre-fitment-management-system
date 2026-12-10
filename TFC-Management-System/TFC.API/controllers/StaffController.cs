
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

/// <summary>
/// Endpoints for the staff dashboard.
/// Staff can view customer service requests, update request statuses,
/// and view or update their own profile.
/// </summary>
[ApiController]
[Authorize(Roles = "Admin,Manager,Staff")]
[Route("api/[controller]")]
public class StaffController : ControllerBase
{
    private static readonly Regex CustomerTag =
        new(@"^\[CUSTOMER:(\d+)\]\s*", RegexOptions.Compiled);

    private readonly TfcDbContext _db;

    public StaffController(TfcDbContext db)
    {
        _db = db;
    }

    // =========================================================
    // VIEW SERVICE REQUESTS
    // =========================================================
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
                status = x.Status != null
                    ? x.Status.StatusName
                    : "Pending",
                service = x.TfcService != null &&
                          x.TfcService.Service != null
                    ? x.TfcService.Service.ServiceName
                    : null,
                centre = x.TfcService != null &&
                         x.TfcService.Tfc != null
                    ? x.TfcService.Tfc.Name
                    : null,
                technician = x.Tasks
                    .OrderByDescending(t => t.TaskId)
                    .Select(t =>
                        t.TechService != null &&
                        t.TechService.Technician != null &&
                        t.TechService.Technician.Person != null
                            ? t.TechService.Technician.Person.FirstName
                              + " "
                              + t.TechService.Technician.Person.LastName
                            : null)
                    .FirstOrDefault()
            })
            .ToListAsync();

        int? ParseId(string? note)
        {
            var match = note == null
                ? null
                : CustomerTag.Match(note);

            return match != null &&
                   match.Success &&
                   int.TryParse(match.Groups[1].Value, out var id)
                ? id
                : null;
        }

        var ids = rows
            .Select(r => ParseId(r.note))
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var customers = await _db.Customers
            .Where(c => ids.Contains(c.CustomerId))
            .Select(c => new
            {
                c.CustomerId,
                c.Person.FirstName,
                c.Person.LastName,
                c.Person.Email
            })
            .ToDictionaryAsync(c => c.CustomerId);

        return Ok(rows.Select(r =>
        {
            var id = ParseId(r.note);
            customers.TryGetValue(id ?? -1, out var customer);

            return new
            {
                r.requestId,
                r.requestDate,
                r.status,
                r.service,
                r.centre,
                r.technician,
                customerId = id,
                customer = customer == null
                    ? null
                    : $"{customer.FirstName} {customer.LastName}".Trim(),
                customerEmail = customer?.Email,
                message = r.note == null
                    ? null
                    : CustomerTag.Replace(r.note, "").Trim()
            };
        }));
    }

    // =========================================================
    // VIEW ASSIGNED CENTRE
    // =========================================================
    [HttpGet("my-centre")]
    public async Task<IActionResult> MyCentre()
    {
        var scope = await CentreScope.ForAsync(_db, User);

        if (scope.SeesAll)
            return Ok(new { name = "All centres" });

        var centreId = scope.TfcId;

        var name = centreId.HasValue
            ? await _db.TyreFitmentCentres
                .Where(x => x.TfcId == centreId.Value)
                .Select(x => x.Name)
                .FirstOrDefaultAsync()
            : null;

        return Ok(new
        {
            name = name ?? "No centre assigned"
        });
    }

    // =========================================================
    // VIEW REQUEST STATUSES
    // =========================================================
    [HttpGet("statuses")]
    public async Task<IActionResult> Statuses()
    {
        return Ok(await _db.Statuses
            .Select(x => new
            {
                x.StatusId,
                x.StatusName
            })
            .ToListAsync());
    }

    // =========================================================
    // UPDATE SERVICE REQUEST STATUS
    // =========================================================
    [HttpPut("requests/{id:int}/status")]
    public async Task<IActionResult> UpdateStatus(
        int id,
        [FromBody] StatusUpdateRequest request)
    {
        var scope = await CentreScope.ForAsync(_db, User);

        var item = await scope.Only(_db.ServiceRequests)
            .FirstOrDefaultAsync(r => r.RequestId == id);

        if (item == null)
        {
            return NotFound(new
            {
                message = "Service request not found."
            });
        }

        var name = request.Status?.Trim();

        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new
            {
                message = "Status is required."
            });
        }

        var status = await _db.Statuses
            .FirstOrDefaultAsync(x => x.StatusName == name);

        if (status == null)
        {
            return BadRequest(new
            {
                message = "That status does not exist in the database."
            });
        }

        item.StatusId = status.StatusId;

        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Request status updated."
        });
    }

    // =========================================================
    // GET LOGGED-IN TECHNICIAN PROFILE
    // GET /api/Staff/profile
    // =========================================================
    [HttpGet("profile")]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> GetMyProfile()
    {
        var personIdValue = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(personIdValue, out var personId))
        {
            return Unauthorized(new
            {
                message = "Invalid login session. Please log in again."
            });
        }

        var technician = await _db.Technicians
            .FirstOrDefaultAsync(t => t.PersonId == personId);

        if (technician == null)
        {
            return NotFound(new
            {
                message = "Technician profile not found."
            });
        }

        var person = await _db.Persons
            .Where(p => p.PersonId == personId)
            .Select(p => new
            {
                p.PersonId,
                p.FirstName,
                p.LastName,
                p.Email,
                p.Street,
                p.Username
            })
            .FirstOrDefaultAsync();

        if (person == null)
        {
            return NotFound(new
            {
                message = "Person profile not found."
            });
        }

        return Ok(person);
    }

    // =========================================================
    // UPDATE LOGGED-IN TECHNICIAN PROFILE
    // PUT /api/Staff/profile
    // =========================================================
    [HttpPut("profile")]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> UpdateMyProfile(
        [FromBody] TechnicianProfileUpdateRequest request)
    {
        var personIdValue = User.FindFirst(
            System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(personIdValue, out var personId))
        {
            return Unauthorized(new
            {
                message = "Invalid login session. Please log in again."
            });
        }

        var technician = await _db.Technicians
            .FirstOrDefaultAsync(t => t.PersonId == personId);

        if (technician == null)
        {
            return NotFound(new
            {
                message = "Technician profile not found."
            });
        }

        if (string.IsNullOrWhiteSpace(request.FirstName))
        {
            return BadRequest(new
            {
                message = "First name is required."
            });
        }

        if (string.IsNullOrWhiteSpace(request.LastName))
        {
            return BadRequest(new
            {
                message = "Last name is required."
            });
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new
            {
                message = "Email address is required."
            });
        }

        var email = request.Email.Trim();

        if (!System.Net.Mail.MailAddress.TryCreate(
                email, out var emailAddress) ||
            !string.Equals(
                emailAddress.Address,
                email,
                StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                message = "Please enter a valid email address."
            });
        }

        var emailExists = await _db.Persons.AnyAsync(p =>
            p.Email == email && p.PersonId != personId);

        if (emailExists)
        {
            return BadRequest(new
            {
                message = "That email address is already in use."
            });
        }

        var person = await _db.Persons
            .FirstOrDefaultAsync(p => p.PersonId == personId);

        if (person == null)
        {
            return NotFound(new
            {
                message = "Person profile not found."
            });
        }

        person.FirstName = request.FirstName.Trim();
        person.LastName = request.LastName.Trim();
        person.Email = email;
        person.Street = request.Street?.Trim();

        await _db.SaveChangesAsync();

        return Ok(new
        {
            message = "Profile updated successfully.",
            profile = new
            {
                person.PersonId,
                person.FirstName,
                person.LastName,
                person.Email,
                person.Street,
                person.Username
            }
        });
    }
}

// =============================================================
// REQUEST MODEL FOR UPDATING A TECHNICIAN PROFILE
// Keep this outside StaffController, at the bottom of this file.
// =============================================================
public class TechnicianProfileUpdateRequest
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Street { get; set; }
}
