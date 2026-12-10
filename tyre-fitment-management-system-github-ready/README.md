# Tyre Fitment Centre Management System

A collaborative web application for managing tyre fitment centre operations. The project combines an ASP.NET Core Web API with a browser-based interface and a SQL Server data layer. It is deployed to Microsoft Azure.

> **Project status:** Academic / portfolio project. Review the security and deployment notes before using it with real customer data.

## Development team

This project was developed collaboratively by:

- **muzinozaza-blip**
- **Thandeka063**

Both developers should use their own GitHub accounts for their contributions. Please update the contribution notes below to reflect the work each person actually completed.

### Contributions

| Developer | Contributions |
|---|---|
| muzinozaza-blip | To be completed jointly with the developer |
| Thandeka063 | To be completed jointly with the developer |

Do not attribute work to either developer until the contribution split has been agreed and verified.

## Technology stack

- C#
- ASP.NET Core Web API (.NET 8)
- Entity Framework Core 8
- Microsoft SQL Server / Azure SQL
- HTML, CSS and JavaScript
- Microsoft Azure App Service

## Application areas

The source currently includes API controllers and browser pages for:

- Authentication and role-based access
- Administration
- Manager operations
- Staff / technician operations
- Customer management
- Service requests
- Payment proof handling

The application also includes centre-scoping logic intended to keep administrative, manager and staff data restricted to the assigned tyre fitment centre.

## Repository layout

```text
.
├── TFC.API/
│   ├── controllers/
│   ├── Models/
│   ├── Properties/
│   ├── wwwroot/
│   ├── Program.cs
│   └── TFC.API.csproj
├── database/
│   └── schema.sql
├── .gitignore
├── CONTRIBUTING.md
├── SECURITY.md
└── README.md
```

## Run locally

### Prerequisites

- Visual Studio 2022 with the ASP.NET and web development workload, or the .NET 8 SDK
- SQL Server (local SQL Server or Azure SQL)
- A database created from a schema compatible with this application

### Setup

1. Clone the repository:

   ```bash
   git clone https://github.com/TFC-Development-Team/tyre-fitment-management-system.git
   cd tyre-fitment-management-system
   ```

2. Create an empty development database and apply the database schema. The checked-in `database/schema.sql` is a schema-only extract; verify it against the current deployed database before using it. It does not contain the original seed records.

3. In `TFC.API`, copy `appsettings.Development.json.example` to `appsettings.Development.json`.

4. Set your local `ConnectionStrings:DefaultConnection` and a unique `Seed:DefaultPassword` in that local file. Never commit this file. Alternatively, use .NET user-secrets or environment variables.

5. Restore dependencies and run:

   ```bash
   dotnet restore TFC.API/TFC.API.csproj
   dotnet run --project TFC.API/TFC.API.csproj
   ```

6. Open the local URL printed by ASP.NET Core.

## Azure deployment

The application is designed to run on Azure App Service with Azure SQL.

Configure these values in the App Service environment settings:

- Connection string named `DefaultConnection` containing the Azure SQL connection string.
- App setting `Seed__DefaultPassword` containing a strong, unique initial password used when creating login accounts for existing people.

Do not put production credentials in source code, `appsettings.json`, screenshots, issues, or commit history.

Health endpoints:

- `/healthz` — checks whether the web application is running.
- `/healthz/db` — checks whether the application can connect to its configured database.

For deployment, verify the Azure SQL schema and centre assignments, configure secrets in App Service, deploy the application, and test each role against the live environment.

## Security and data protection

- Never commit database backups or production/customer data.
- Never commit connection strings, passwords, tokens, publish profiles, or Azure credentials.
- The included schema file intentionally excludes the sample/data inserts from the supplied project archive.
- Review `SECURITY.md` before making the repository public.
- Change any initial account passwords and test access controls before real-world use.

## Screenshots

Add approved screenshots to `docs/screenshots/` and embed them here. Ensure screenshots do not expose customer details, email addresses, phone numbers, identity numbers, passwords, or other private information.

## Collaboration

See [CONTRIBUTING.md](CONTRIBUTING.md) for the branch, commit, and pull-request workflow.

## License

No open-source license has been selected yet. Do not assume this project is licensed for reuse until both developers have agreed on the ownership and license terms.
