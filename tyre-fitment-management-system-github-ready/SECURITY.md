# Security

This is an academic / portfolio project. Do not use it with real customer information until it has received a security review.

## Reporting a vulnerability

Please do not publish passwords, tokens, personal data, or exploit details in a public issue. Contact the repository maintainers privately.

## Repository safety checklist

- Keep `appsettings.Development.json` local and untracked.
- Store Azure connection strings and `Seed__DefaultPassword` in App Service configuration or a secret manager.
- Do not upload `.publishsettings`, publish profiles, certificates, private keys, database backups, or production exports.
- Do not commit customer names, identity numbers, addresses, phone numbers, emails, or payment proof files.
- Rotate any credential that may have been committed in the past; deleting it from the latest commit does not remove it from Git history.
- Use unique passwords and change initial seeded passwords before production use.
