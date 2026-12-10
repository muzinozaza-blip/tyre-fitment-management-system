# Azure deployment notes

The application is an ASP.NET Core .NET 8 application intended for Azure App Service with Azure SQL.

## App Service configuration

Configure the following in **App Service → Settings → Environment variables**:

- A connection string named `DefaultConnection` with type `SQLAzure`.
- An app setting named `Seed__DefaultPassword` with a strong, unique initial password.

Do not commit the production connection string or initial password.

## Database

The repository contains `../database/schema.sql`, a schema-only extract from the supplied project archive. It intentionally excludes the original INSERT statements because the archive's data may contain personal or test-account information. Before using this schema, compare it with the current Azure SQL database and confirm that it matches the deployed application's expected tables and columns.

Do not run scripts that drop, recreate, or overwrite a production database without a verified backup and an approved migration plan.

## Deploy

Publish `TFC.API` to the intended Azure App Service using Visual Studio or an approved CI/CD workflow. Configure the database connection and seed password before testing authentication.

## Verify

- `https://YOUR-APP.azurewebsites.net/healthz`
- `https://YOUR-APP.azurewebsites.net/healthz/db`

Then test sign-in and permissions for Admin, Manager, Staff, and Customer accounts. Verify that centre-scoped users cannot view or modify another centre's records.

## Before production use

Review authentication, password lifecycle, account recovery, validation, authorization, logging, backups, monitoring, and privacy requirements. The included code and notes do not constitute a production security certification.
