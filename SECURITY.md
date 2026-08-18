# Security Notes

## Database connection string

`appsettings.json` intentionally ships with an **empty** `ConnectionStrings:DefaultConnection`. Real
credentials must never be committed to source control.

- **Local development**: the connection string is stored via .NET User Secrets, which live outside
  the repo at `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json`. To set it up on a new
  machine:
  ```powershell
  cd PharmaSuital.Web
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=...;Database=...;User Id=...;Password=...;Encrypt=True;TrustServerCertificate=True;MultipleActiveResultSets=true;"
  ```
  ASP.NET Core automatically loads User Secrets in the `Development` environment — no code change
  needed.

- **Production / other environments**: set the connection string via an environment variable using
  the standard ASP.NET Core double-underscore convention (no code change needed either):
  ```
  ConnectionStrings__DefaultConnection=Server=...;Database=...;User Id=...;Password=...;Encrypt=True;
  ```
  Prefer a managed secret store (Azure Key Vault, AWS Secrets Manager, etc.) feeding that environment
  variable over a plain `.env` file where possible.

## Seeded admin account

On first run against an empty database, the app seeds a default `Admin` user (email configurable via
`AppSettings:SeedAdminEmail`, default `admin@pharmasuital.com`). The password is now **randomly
generated at seed time** and printed once to the application log at startup
(`LogWarning` level) — it is never hardcoded in source. **Log in and change it immediately** after
first startup; it is not shown again after that log line scrolls out of your console history.

## Password policy

`IdentitySettings` in `appsettings.json` controls Identity's password rules. Keep these at a
reasonable minimum for a system handling financial and medical data (see current values in that
file) rather than loosening them for convenience.
