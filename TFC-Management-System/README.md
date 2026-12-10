# Tyre Fitment Centre Management System

This is a project Thandeka and I worked on together. We built it to help a tyre fitment centre manage its day-to-day work through a web application, an API and a SQL Server database.

The application is built with **C#**, **ASP.NET Core Web API (.NET 8)**, **Entity Framework Core**, **SQL Server**, **HTML**, **CSS** and **JavaScript**. We also deployed the application to **Microsoft Azure**.

**Live application:** https://tyrefitment-2026-h7and9cuc8f7drdn.southafricanorth-01.azurewebsites.net

## Who worked on what

We both contributed to building and completing the project. We shared ideas, worked through problems and tested the application together.

- **My work — muzinozaza-blip:** I focused mainly on the backend, ASP.NET Core API, server-side functionality and Azure hosting/deployment.
- **Thandeka's work — Thandeka063:** Thandeka focused mainly on the frontend, including the pages, layout, styling and browser-side functionality.
- **Work we did together:** We worked together on the database design and integration, connecting the frontend to the API, testing, fixing issues and making sure the different parts worked together.

GitHub: [muzinozaza-blip](https://github.com/muzinozaza-blip) · [Thandeka063](https://github.com/Thandeka063)

## What the application includes

The current source includes:

- Login and authentication
- Admin, manager, staff/technician and customer areas
- Customer management
- Service requests
- Payment proof handling
- Centre-level data scoping
- A browser-based interface served by the ASP.NET Core application
- SQL Server data access through Entity Framework Core
- Azure App Service deployment support

## Technologies

- C# and .NET 8
- ASP.NET Core Web API
- Entity Framework Core 8
- Microsoft SQL Server / Azure SQL
- HTML, CSS and JavaScript
- Microsoft Azure App Service

## Project structure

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
├── docs/
│   ├── AZURE-DEPLOYMENT.md
│   └── screenshots/
├── CONTRIBUTING.md
├── SECURITY.md
└── README.md
```

## Run it on your computer

### You will need

- Visual Studio 2022 with the ASP.NET and web development workload, or the .NET 8 SDK
- SQL Server (local SQL Server or Azure SQL)
- A development database with the tables expected by the application

### Setup

1. Clone this repository:

   ```bash
   git clone https://github.com/TFC-Development-Team/tyre-fitment-management-system.git
   cd tyre-fitment-management-system
   ```

2. Create an empty development database. The `database/schema.sql` file contains a schema-only extract and does not include the original seed records. Check it against the database version you intend to use before running it.

3. In the `TFC.API` folder, copy `appsettings.Development.json.example` to `appsettings.Development.json`.

4. Add your own local `ConnectionStrings:DefaultConnection` and a unique `Seed:DefaultPassword` to that local file. Keep the file on your computer; do not commit it. You can also use .NET user-secrets or environment variables.

5. Restore and run the project:

   ```bash
   dotnet restore TFC.API/TFC.API.csproj
   dotnet run --project TFC.API/TFC.API.csproj
   ```

6. Open the local address shown in the terminal.

## Azure deployment

We deployed the application using Azure App Service with an Azure SQL database. To configure another deployment, set the following in **App Service → Settings → Environment variables**:

- A connection string named `DefaultConnection` with the Azure SQL connection string.
- An app setting named `Seed__DefaultPassword` with a strong, unique initial password.

Do not put production credentials in this repository. More deployment notes are in [docs/AZURE-DEPLOYMENT.md](docs/AZURE-DEPLOYMENT.md).

The application includes these health-check routes:

- `/healthz` — checks whether the application is running.
- `/healthz/db` — checks whether the application can reach its configured database.

## Screenshots

I will add screenshots of the application here once we have selected images that do not show real customer information or other private details. The `docs/screenshots/` folder is ready for them.

## Before using the project

This repository is for learning and portfolio purposes. Before using it with real customer information, review authentication, permissions, account setup, backups, logging and privacy requirements. Do not upload database backups, customer records, passwords, connection strings, Azure publishing profiles or other secrets.

See [SECURITY.md](SECURITY.md) for the security checklist and [CONTRIBUTING.md](CONTRIBUTING.md) for how we can continue working on the project together.
