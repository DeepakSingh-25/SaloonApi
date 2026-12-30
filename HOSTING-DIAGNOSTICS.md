# Hosted Saloon API diagnostics

## Evidence

The public `https://saloon.doasp.net/api/content` endpoint returned HTTP 503 with the application's generic database-unavailable response. This confirms an application failure, not a diagnosis of a Neon outage.

Both the committed appsettings and the existing `artifacts/monster-publish` artifact omit the database password. Development succeeds because `appsettings.Local.json` supplies it; that file is intentionally excluded from publishing. A hosting environment override may already exist, but it cannot be checked without hosting access.

The previous published binary was reproduced locally in Production mode without a database password:

| Configuration | Content | Login with deliberately incorrect password |
|---|---|---|
| Previous publish, no secret | 503 | 500 |
| Updated diagnostics build, no secret | 503, correlated trace | 503, correlated trace |
| Updated build with current Neon secret | 200 | 401, expected authentication rejection |

All configured tests used read-only PostgreSQL sessions. No source or Neon records were changed. These results make a missing hosting secret the leading explanation, but the actual hosted configuration/log must be checked before declaring the live issue resolved.

## Configure only the Saloon website

In the hosting panel's environment variables for `saloon.doasp.net`, configure **ConnectionStrings__Saloon** with the complete working PostgreSQL connection string, including its password. Keep **ASPNETCORE_ENVIRONMENT=Production**. Obtain the value privately from the existing local settings; do not put it in chat, Git, frontend code, URLs, or logs. Do not copy the pgloader-specific `endpoint=...;` password prefix into Npgsql configuration.

MonsterASP documents per-website environment variables here: https://help.monsterasp.net/websites/configuration/environment-variables

The target must remain `ep-square-river-bsyv5myq.c-7.ap-southeast-1.aws.neon.tech:5432`, database `neondb`. The application enforces certificate/hostname verification and rejects other database destinations.

## Deploy and inspect

Publish output is in `artifacts/neon-hosting-release`; the ZIP beside it contains only the runtime application files. It contains no local database password, local settings, logs, or Data Protection keys. Configure the hosting secret separately.

Deploy only to the Saloon website. Preserve the server's existing `App_Data/keys` folder and any hosting-managed configuration/environment values. Do not enable synchronization options that delete unrelated server files. Do not publish local DPAPI-encrypted keys to another machine. A local key file already tracked in the repository was left unchanged, but `App_Data` is now excluded from publish output.

Restart/recycle only the Saloon application's pool if the hosting panel requires it to load environment changes. Then call `/api/content` again.

On failure, the response contains `traceId` and the `X-Trace-Id` header. Match this to a JSON line in **App_Data/diagnostics/errors.jsonl** using the hosting file manager. Logs rotate to `errors.previous.jsonl` at 2 MiB, retaining at most two files. The folder is not served by the application. If file writing is unavailable, the same sanitized event goes to the host's application console log.

| Log category | What to check |
|---|---|
| configuration.missing_password | Per-website `ConnectionStrings__Saloon` secret was not supplied |
| configuration.missing_username | Username absent from the connection string |
| configuration.invalid_connection_string | Connection string syntax; use Npgsql key/value format |
| configuration.destination_not_allowed | Incorrect hostname, database, or port; do not relax the guard |
| database.authentication / 28P01 | Current Neon role/password |
| connection.dns | Hosting DNS resolution |
| connection.network | Outbound hosting access to the Neon hostname on TCP 5432 |
| connection.timeout | Connection/query timeout; compare host network and database availability |
| connection.tls | Hosting trust store and TLS/certificate chain; do not disable verification |
| database.schema / 42P01 or 42703 | Expected migrated `dbo` table/column names |
| database.permission / 42501 | Role privileges on the migrated schema |
| application.unexpected | Non-database application failure; exception type and route identify the affected code |

Logs deliberately omit exception messages/details, SQL text, connection strings, passwords, request bodies, cookies, headers, query strings, and concrete route parameter values. Login and other previously unhandled failures now pass through the same safe handler. Startup diagnostics confirm configuration presence only, not database connectivity.

Verification commands:

```powershell
dotnet run --project tests/Beauty.Api.DiagnosticsChecks -c Release
dotnet build beauty.slnx -c Release
dotnet publish src/Presentation/Beauty.Api -c Release -o artifacts/neon-hosting-release
```

The diagnostic tests inject synthetic secrets into errors and requests and assert they are absent from HTTP responses, file logs, and ILogger events.
