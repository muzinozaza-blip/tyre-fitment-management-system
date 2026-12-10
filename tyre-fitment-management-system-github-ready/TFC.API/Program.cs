using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using TFC.API.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();

// Azure App Service terminates HTTPS at its front end and forwards plain HTTP to the app.
// Without this, the app thinks every request is HTTP: redirect loops and cookies that never stick.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "TFC.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        // Always Secure in Azure (HTTPS); SameAsRequest keeps http://localhost working in development.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.LoginPath = "/";
        options.AccessDeniedPath = "/";
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return System.Threading.Tasks.Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return System.Threading.Tasks.Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "ConnectionStrings:DefaultConnection is missing. Locally, set it in appsettings.Development.json. " +
        "In Azure App Service, add a Connection string named DefaultConnection (type SQLAzure) under Settings > Environment variables.");
}

builder.Services.AddDbContext<TfcDbContext>(options =>
    options.UseSqlServer(connectionString, sql =>
        // Azure SQL (especially the serverless tier) drops connections or auto-pauses; retry instead of failing.
        sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null)
           .CommandTimeout(60)));

var app = builder.Build();

app.UseForwardedHeaders();

// Database setup must never stop the website from starting: log the problem and keep running,
// so /healthz still answers and the real error is visible in the Azure log stream.
try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<TfcDbContext>();
    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    await TFC.API.AuthDatabaseInitializer.InitializeAsync(db, config, app.Environment, logger);
}
catch (Exception ex)
{
    app.Logger.LogError(ex, "Database initialisation failed. The site will start, but logins and data calls will fail until this is fixed.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Anonymous diagnostics: /healthz = app is up, /healthz/db = app can reach the database.
app.MapGet("/healthz", () => Results.Ok(new { status = "ok" }));
app.MapGet("/healthz/db", async (TfcDbContext db) =>
{
    try
    {
        return await db.Database.CanConnectAsync()
            ? Results.Ok(new { status = "ok", database = "reachable" })
            : Results.Json(new { status = "error", database = "unreachable" }, statusCode: 503);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Database health check failed.");
        return Results.Json(new { status = "error", database = "unreachable" }, statusCode: 503);
    }
});

app.Run();
