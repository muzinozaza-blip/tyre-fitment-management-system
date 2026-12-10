using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

namespace TFC.API.controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly TfcDbContext _context;

    public AuthController(TfcDbContext context)
    {
        _context = context;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var username = request.Username?.Trim();
        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "Username and password are required." });

        var account = await _context.AuthUsers
            .Include(a => a.Person)
            .FirstOrDefaultAsync(a => a.Person != null && a.Person.Username == username && a.IsActive);

        if (account == null || account.Person == null || !PasswordHelper.Verify(request.Password, account.PasswordHash))
            return Unauthorized(new { message = "Invalid username or password." });

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, account.PersonId.ToString()),
            new(ClaimTypes.Name, account.Person.Username ?? username),
            new(ClaimTypes.GivenName, account.Person.FirstName ?? string.Empty),
            new(ClaimTypes.Role, account.Role)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            principal,
            new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddHours(8) });

        return Ok(new
        {
            personId = account.PersonId,
            firstName = account.Person.FirstName,
            lastName = account.Person.LastName,
            username = account.Person.Username,
            role = account.Role
        });
    }


    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName) ||
            string.IsNullOrWhiteSpace(request.Username) ||
            string.IsNullOrWhiteSpace(request.Password))
            return BadRequest(new { message = "First name, username and password are required." });

        if (request.Password.Length < 8)
            return BadRequest(new { message = "Password must be at least 8 characters." });

        var username = request.Username.Trim();
        if (await _context.Persons.AnyAsync(x => x.Username == username))
            return Conflict(new { message = "That username is already in use." });

        var person = new Person
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName?.Trim(),
            Email = request.Email?.Trim(),
            Username = username,
            IdNo = request.IdNo?.Trim(),
            Street = request.Street?.Trim()
        };

        var strategy = _context.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            _context.Persons.Add(person);
            await _context.SaveChangesAsync();

            _context.Customers.Add(new Customer { PersonId = person.PersonId });
            _context.AuthUsers.Add(new AuthUser
            {
                PersonId = person.PersonId,
                PasswordHash = PasswordHelper.Hash(request.Password),
                Role = "Customer",
                IsActive = true
            });
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
        });

        return Ok(new { message = "Customer account created.", username = person.Username });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Ok(new { message = "Logged out." });
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        if (!(User.Identity?.IsAuthenticated ?? false))
            return Unauthorized(new { message = "Not logged in." });

        return Ok(new
        {
            personId = User.FindFirstValue(ClaimTypes.NameIdentifier),
            username = User.Identity?.Name,
            firstName = User.FindFirstValue(ClaimTypes.GivenName),
            role = User.FindFirstValue(ClaimTypes.Role)
        });
    }
}

public class RegisterRequest
{
    public string FirstName { get; set; } = string.Empty;
    public string? LastName { get; set; }
    public string? Email { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? IdNo { get; set; }
    public string? Street { get; set; }
    public string Password { get; set; } = string.Empty;
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public static class PasswordHelper
{
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"100000.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string stored)
    {
        var parts = stored.Split('.', 3);
        if (parts.Length != 3 || !int.TryParse(parts[0], out int iterations) || iterations <= 0)
            return false;

        try
        {
            byte[] salt = Convert.FromBase64String(parts[1]);
            byte[] expected = Convert.FromBase64String(parts[2]);
            if (expected.Length == 0) return false;

            byte[] actual = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);

            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
