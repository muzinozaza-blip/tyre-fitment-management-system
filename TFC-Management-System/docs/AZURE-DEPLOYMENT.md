# Azure deployment notes

We deployed this application to Azure App Service and connected it to Azure SQL. These notes are for setting up another environment; never copy production secrets into source control.

## App Service configuration

In **App Service → Settings → Environment variables**, configure:

- A connection string named `DefaultConnection` with type `SQLAzure` and your Azure SQL connection string.
- An app setting named `Seed__DefaultPassword` with a strong, unique initial password.

Keep credentials in Azure configuration or a secret manager, not in `appsettings.json`, source files or GitHub.

## Database

The repository includes `../database/schema.sql`, a schema-only extract from the supplied project files. It intentionally excludes the original INSERT statements. Check the schema against the database you intend to use before running it.

Do not run scripts that drop, recreate or overwrite a production database without a verified backup and an approved migration plan.

## Deploy and verify

Publish `TFC.API` to the intended Azure App Service using Visual Studio or an approved CI/CD workflow. Configure the database connection and initial seed password before testing authentication.

- `/healthz` checks whether the application is running.
- `/healthz/db` checks whether the application can reach the configured database.

After deployment, test sign-in and permissions for Admin, Manager, Staff and Customer accounts. Also check that centre-scoped users cannot access another centre's records.

## Before real-world use

Review authentication, password changes, account recovery, input validation, authorization, logging, backups, monitoring and privacy requirements. These notes are not a production security certification.
