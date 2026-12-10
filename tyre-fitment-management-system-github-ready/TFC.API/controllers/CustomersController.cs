using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TFC.API.Models;

namespace TFC.API.controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CustomersController : ControllerBase
    {
        private readonly TfcDbContext _context;

        public CustomersController(TfcDbContext context)
        {
            _context = context;
        }
        [HttpGet]
        [Authorize(Roles = "Admin,Manager,Staff")]
        public async Task<IActionResult> GetCustomers()
        {
            var scope = await CentreScope.ForAsync(_context, User);
            var ids = await scope.CustomerIdsAsync(_context);
            var query = _context.Customers.AsQueryable();
            if (ids != null) query = query.Where(c => ids.Contains(c.CustomerId));
            var customers = await query
                .Select(c => new
                {
                    c.CustomerId,
                    c.PersonId,
                    FirstName = c.Person != null ? c.Person.FirstName : null,
                    LastName = c.Person != null ? c.Person.LastName : null,
                    Email = c.Person != null ? c.Person.Email : null,
                    Username = c.Person != null ? c.Person.Username : null,
                    IdNo = c.Person != null ? c.Person.IdNo : null,
                    Street = c.Person != null ? c.Person.Street : null
                })
                .ToListAsync();

            return Ok(customers);
        }

        [HttpGet("{id:int}")]
        [Authorize(Roles = "Admin,Manager,Staff")]
        public async Task<IActionResult> GetCustomer(int id)
        {
            var scope = await CentreScope.ForAsync(_context, User);
            var visible = await scope.CustomerIdsAsync(_context);
            if (visible != null && !visible.Contains(id)) return NotFound();
            var customer = await _context.Customers
                .Include(c => c.Person)
                .Where(c => c.CustomerId == id)
                .Select(c => new
                {
                    c.CustomerId,
                    c.PersonId,
                    FirstName = c.Person != null ? c.Person.FirstName : null,
                    LastName = c.Person != null ? c.Person.LastName : null,
                    Email = c.Person != null ? c.Person.Email : null,
                    Username = c.Person != null ? c.Person.Username : null,
                    IdNo = c.Person != null ? c.Person.IdNo : null,
                    Street = c.Person != null ? c.Person.Street : null
                })
                .FirstOrDefaultAsync();

            if (customer == null)
            {
                return NotFound();
            }

            return Ok(customer);
        }
        [HttpPost]
        [Authorize(Roles = "Admin,Manager,Staff")]
        public async Task<IActionResult> CreateCustomer([FromBody] CustomerCreateRequest request)
        {
            var scope = await CentreScope.ForAsync(_context, User);
            // Bind to a DTO, not the Person entity, so callers cannot set PersonId/LocationId themselves.
            var person = new Person
            {
                FirstName = request.FirstName, LastName = request.LastName, Email = request.Email,
                Username = request.Username, IdNo = request.IdNo, Street = request.Street
            };
            if (string.IsNullOrWhiteSpace(person.FirstName) || string.IsNullOrWhiteSpace(person.Username))
                return BadRequest(new { message = "First name and username are required." });

            person.FirstName = person.FirstName.Trim();
            person.LastName = person.LastName?.Trim();
            person.Email = person.Email?.Trim();
            person.Username = person.Username.Trim();
            person.IdNo = person.IdNo?.Trim();
            person.Street = person.Street?.Trim();

            if (await _context.Persons.AnyAsync(x => x.Username == person.Username))
                return Conflict(new { message = "That username already exists." });

            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                _context.Persons.Add(person);
                await _context.SaveChangesAsync();

                var customer = new Customer { PersonId = person.PersonId };
                _context.Customers.Add(customer);
                // Link the new customer to the creating staff member's centre.
                if (scope.TfcId.HasValue)
                    _context.CustomersTyreFitmentCentres.Add(new CustomersTyreFitmentCentre { Customer = customer, TfcId = scope.TfcId });

                // Without an AuthUsers row the customer exists but can never log in.
                if (!string.IsNullOrWhiteSpace(request.Password))
                {
                    _context.AuthUsers.Add(new AuthUser
                    {
                        PersonId = person.PersonId,
                        PasswordHash = PasswordHelper.Hash(request.Password),
                        Role = "Customer",
                        IsActive = true
                    });
                }
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok(new
                {
                    customerId = customer.CustomerId,
                    personId = person.PersonId,
                    firstName = person.FirstName,
                    lastName = person.LastName,
                    email = person.Email,
                    username = person.Username,
                    idNo = person.IdNo,
                    street = person.Street
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }
        [HttpGet("me")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Me()
        {
            var personIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(personIdText, out var personId)) return Unauthorized();
            var customer = await _context.Customers.Include(x => x.Person)
                .FirstOrDefaultAsync(x => x.PersonId == personId);
            if (customer == null) return NotFound(new { message = "Customer profile not found." });
            return Ok(new
            {
                customerId = customer.CustomerId,
                personId = customer.PersonId,
                firstName = customer.Person.FirstName,
                lastName = customer.Person.LastName,
                email = customer.Person.Email,
                username = customer.Person.Username,
                idNo = customer.Person.IdNo,
                street = customer.Person.Street
            });
        }

        [HttpGet("vehicles")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> MyVehicles()
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            return Ok(await _context.Vehicles
                .Where(v => v.CustomerId == customerId)
                .Select(v => new
                {
                    v.VehicleId, v.RegistrationNumber, v.VehicleModel, v.Year,
                    make = v.VehicleMake != null ? v.VehicleMake.VehicleMakeName : null,
                    type = v.VehicleType != null ? v.VehicleType.VehicleTypeName : null
                }).ToListAsync());
        }

        [HttpGet("vehicle-lookups")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> VehicleLookups()
        {
            return Ok(new
            {
                makes = await _context.VehicleMakes.OrderBy(x => x.VehicleMakeName).Select(x => new { id = x.Vmid, name = x.VehicleMakeName }).ToListAsync(),
                types = await _context.VehicleTypes.OrderBy(x => x.VehicleTypeName).Select(x => new { id = x.Vtid, name = x.VehicleTypeName }).ToListAsync()
            });
        }

        [HttpPost("vehicles")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> AddVehicle([FromBody] VehicleCreateRequest request)
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            if (string.IsNullOrWhiteSpace(request.RegistrationNumber))
                return BadRequest(new { message = "Registration number is required." });
            if (request.VehicleMakeId.HasValue && !await _context.VehicleMakes.AnyAsync(x => x.Vmid == request.VehicleMakeId))
                return BadRequest(new { message = "Selected vehicle make does not exist." });
            if (request.VehicleTypeId.HasValue && !await _context.VehicleTypes.AnyAsync(x => x.Vtid == request.VehicleTypeId))
                return BadRequest(new { message = "Selected vehicle type does not exist." });

            var vehicle = new Vehicle
            {
                CustomerId = customerId.Value,
                RegistrationNumber = request.RegistrationNumber.Trim().ToUpperInvariant(),
                VehicleMakeId = request.VehicleMakeId,
                VehicleModel = request.VehicleModel?.Trim(),
                VehicleTypeId = request.VehicleTypeId,
                Year = request.Year?.Trim()
            };
            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Vehicle added.", vehicleId = vehicle.VehicleId });
        }

        [HttpDelete("vehicles/{id:int}")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> DeleteVehicle(int id)
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            var vehicle = await _context.Vehicles.FirstOrDefaultAsync(v => v.VehicleId == id && v.CustomerId == customerId);
            if (vehicle == null) return NotFound(new { message = "Vehicle not found." });
            _context.Vehicles.Remove(vehicle);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Vehicle removed." });
        }

        [HttpPut("profile")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> UpdateProfile([FromBody] CustomerProfileUpdateRequest request)
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            var customer = await _context.Customers.Include(x => x.Person).FirstOrDefaultAsync(x => x.CustomerId == customerId);
            if (customer == null) return NotFound();
            if (!string.IsNullOrWhiteSpace(request.Email)) customer.Person.Email = request.Email.Trim();
            customer.Person.FirstName = request.FirstName?.Trim();
            customer.Person.LastName = request.LastName?.Trim();
            customer.Person.IdNo = request.IdNo?.Trim();
            customer.Person.Street = request.Street?.Trim();
            await _context.SaveChangesAsync();
            return Ok(new { message = "Profile updated." });
        }

        [HttpGet("services")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> AvailableServices()
        {
            return Ok(await _context.TyreFitmentCentresServices
                .Include(x => x.Service).Include(x => x.Tfc)
                .Where(x => x.Service != null)
                .Select(x => new
                {
                    id = x.TfcsId,
                    name = x.Service!.ServiceName,
                    description = x.Service.ServiceDescription,
                    price = x.ServicePrice,
                    centre = x.Tfc != null ? x.Tfc.Name : "Fitment Centre"
                }).ToListAsync());
        }

        [HttpPost("requests")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> CreateRequest([FromBody] CustomerRequestCreateRequest request)
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            if (!await _context.TyreFitmentCentresServices.AnyAsync(x => x.TfcsId == request.TfcServiceId))
                return BadRequest(new { message = "Please select a valid service." });

            // Remember which centre this customer deals with (so centre staff can see them).
            var requestCentre = await _context.TyreFitmentCentresServices
                .Where(x => x.TfcsId == request.TfcServiceId).Select(x => x.TfcId).FirstOrDefaultAsync();
            if (requestCentre.HasValue && !await _context.CustomersTyreFitmentCentres
                    .AnyAsync(x => x.CustomerId == customerId && x.TfcId == requestCentre))
                _context.CustomersTyreFitmentCentres.Add(new CustomersTyreFitmentCentre { CustomerId = customerId, TfcId = requestCentre });

            var note = $"[CUSTOMER:{customerId}] {request.Note?.Trim()}";
            var item = new ServiceRequest
            {
                TfcServiceId = request.TfcServiceId,
                RequestDate = DateTime.Now,
                Note = note.Length > 200 ? note[..200] : note
            };
            _context.ServiceRequests.Add(item);
            await _context.SaveChangesAsync();
            return Ok(new { message = "Service request submitted.", requestId = item.RequestId });
        }

        [HttpGet("requests")]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> MyRequests()
        {
            var customerId = await CurrentCustomerId();
            if (customerId == null) return Unauthorized();
            var tag = $"[CUSTOMER:{customerId}]";
            return Ok(await _context.ServiceRequests
                .Include(x => x.Status).Include(x => x.TfcService).ThenInclude(x => x!.Service)
                .Where(x => x.Note != null && x.Note.StartsWith(tag))
                .OrderByDescending(x => x.RequestDate)
                .Select(x => new
                {
                    requestId = x.RequestId, requestDate = x.RequestDate,
                    service = x.TfcService != null && x.TfcService.Service != null ? x.TfcService.Service.ServiceName : null,
                    status = x.Status != null ? x.Status.StatusName : "Pending",
                    note = x.Note!.Replace(tag, "").Trim()
                }).ToListAsync());
        }

        private async Task<int?> CurrentCustomerId()
        {
            var personIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(personIdText, out var personId)) return null;
            return await _context.Customers.Where(x => x.PersonId == personId).Select(x => (int?)x.CustomerId).FirstOrDefaultAsync();
        }

    }
}

namespace TFC.API.controllers
{

    public class VehicleCreateRequest
    {
        public string RegistrationNumber { get; set; } = "";
        public int? VehicleMakeId { get; set; }
        public string? VehicleModel { get; set; }
        public int? VehicleTypeId { get; set; }
        public string? Year { get; set; }
    }
    public class CustomerProfileUpdateRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? IdNo { get; set; }
        public string? Street { get; set; }
    }
    public class CustomerRequestCreateRequest
    {
        public int TfcServiceId { get; set; }
        public string? Note { get; set; }
    }

    public class CustomerCreateRequest
    {
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Username { get; set; }
        public string? IdNo { get; set; }
        public string? Street { get; set; }
        public string? Password { get; set; }
    }
}
