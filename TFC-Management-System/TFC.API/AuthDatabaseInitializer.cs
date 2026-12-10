using Microsoft.EntityFrameworkCore;
using TFC.API.Models;
using TFC.API.controllers;

namespace TFC.API;

public static class AuthDatabaseInitializer
{
    public static async System.Threading.Tasks.Task InitializeAsync(
        TfcDbContext db, IConfiguration config, IHostEnvironment env, ILogger logger)
    {
        // The core tables must already exist (they come from your SQL script / bacpac import).
        // Only AuthUsers is created here.
        var personsTable = await db.Database
            .SqlQueryRaw<int>("SELECT CASE WHEN OBJECT_ID(N'dbo.Persons', N'U') IS NULL THEN 0 ELSE 1 END AS [Value]")
            .FirstAsync();
        if (personsTable == 0)
        {
            logger.LogError("Table dbo.Persons was not found in the connected database. Import your schema/data into Azure SQL first.");
            return;
        }

        await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.AuthUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AuthUsers
    (
        Person_ID INT NOT NULL PRIMARY KEY,
        PasswordHash VARCHAR(500) NOT NULL,
        Role VARCHAR(30) NOT NULL,
        IsActive BIT NOT NULL CONSTRAINT DF_AuthUsers_IsActive DEFAULT (1),
        CONSTRAINT FK_AuthUsers_Persons FOREIGN KEY (Person_ID) REFERENCES dbo.Persons(Person_ID) ON DELETE CASCADE
    );
END");

        // Proof-of-payment uploads (files are stored in the database so they survive redeployments).
        await db.Database.ExecuteSqlRawAsync(@"
IF OBJECT_ID(N'dbo.PaymentProofs', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PaymentProofs
    (
        Proof_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PaymentProofs PRIMARY KEY,
        Request_ID INT NOT NULL CONSTRAINT FK_PaymentProofs_Requests REFERENCES dbo.Service_Requests(Request_ID) ON DELETE CASCADE,
        Customer_ID INT NULL,
        File_Name VARCHAR(200) NOT NULL,
        Content_Type VARCHAR(100) NOT NULL,
        File_Size INT NOT NULL,
        File_Data VARBINARY(MAX) NOT NULL,
        Reference NVARCHAR(100) NULL,
        Uploaded_At DATETIME NOT NULL CONSTRAINT DF_PaymentProofs_Uploaded DEFAULT (GETDATE()),
        Review_Status VARCHAR(20) NOT NULL CONSTRAINT DF_PaymentProofs_Review DEFAULT ('Pending'),
        Reviewed_By INT NULL,
        Reviewed_At DATETIME NULL
    );
    CREATE INDEX IX_PaymentProofs_Request ON dbo.PaymentProofs(Request_ID);
END");

        // Configure Seed:DefaultPassword through user-secrets or an environment variable.
        // Never use a shared or hard-coded default password.
        var seedPassword = config["Seed:DefaultPassword"];

        if (string.IsNullOrWhiteSpace(seedPassword))
        {
            logger.LogWarning("Seed:DefaultPassword is not set, so no login accounts were created for existing people. " +
                              "Add an app setting named Seed__DefaultPassword, then restart the app.");
            return;
        }

        // One set-based query instead of 4 queries per person (much faster over the network to Azure).
        var existing = await db.AuthUsers.Select(a => a.PersonId).ToListAsync();
        var admins = (await db.Itadmins.Select(x => x.PersonId).ToListAsync()).ToHashSet();
        var managers = (await db.Managers.Select(x => x.PersonId).ToListAsync()).ToHashSet();
        var techs = (await db.Technicians.Select(x => x.PersonId).ToListAsync()).ToHashSet();
        var customers = (await db.Customers.Select(x => x.PersonId).ToListAsync()).ToHashSet();
        var people = await db.Persons
            .Where(p => p.Username != null && p.Username != "" && !existing.Contains(p.PersonId))
            .Select(p => p.PersonId)
            .ToListAsync();

        foreach (var personId in people)
        {
            string? role = null;
            if (admins.Contains(personId)) role = "Admin";
            else if (managers.Contains(personId)) role = "Manager";
            else if (techs.Contains(personId)) role = "Staff";
            else if (customers.Contains(personId)) role = "Customer";
            if (role == null) continue;

            db.AuthUsers.Add(new AuthUser
            {
                PersonId = personId,
                PasswordHash = PasswordHelper.Hash(seedPassword),
                Role = role,
                IsActive = true
            });
        }

        await db.SaveChangesAsync();
    }
}
