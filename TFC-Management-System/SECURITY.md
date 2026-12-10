# Security notes

This is a learning and portfolio project. Please do not use it with real customer information until the application has had a proper security review.

## Keep private information out of GitHub

- Keep `appsettings.Development.json` on your own computer and do not commit it.
- Store Azure connection strings and `Seed__DefaultPassword` in App Service configuration or a secret manager.
- Do not upload Azure publish profiles, `.pubxml` files, certificates, private keys, database backups or production exports.
- Do not commit customer names, ID numbers, addresses, phone numbers, email addresses or payment proof files.
- If a credential has ever been committed, rotate it. Removing it from the latest version does not remove it from Git history.
- Use unique passwords and change any initial account passwords before real-world use.

## Reporting a security issue

Please don't post passwords, tokens, personal information or exploit details in a public issue. Contact the repository maintainers privately instead.
