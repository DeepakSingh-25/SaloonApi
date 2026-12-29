# Saloon on Neon PostgreSQL

The API now uses Npgsql 10.0.4 and the migrated `dbo` schema. Its public `/api/...` contract remains unchanged, so the Angular application continues using its existing proxy.

## Connection configuration

The only allowed remote destination is:

```text
Host=ep-square-river-bsyv5myq.c-7.ap-southeast-1.aws.neon.tech;Port=5432;Database=neondb;Username=neondb_owner;SSL Mode=VerifyFull;Timezone=UTC
```

Supply the complete connection string, including its password, through the hosting environment's `ConnectionStrings__Saloon` secret. No pgloader endpoint-password prefix is needed: Npgsql supports Neon TLS/SNI directly. Certificate and hostname verification are enforced by `SaloonDatabase`.

For this workstation, `src/Presentation/Beauty.Api/appsettings.Local.json` contains the private connection string. This file is ignored by Git and excluded from both build-copy and publish output. Environment variables and command-line configuration override local settings. Never put the database password in Angular, a URL, source control, or a shell argument.

Run locally from the repository:

```powershell
dotnet run --project src/Presentation/Beauty.Api --no-launch-profile --urls http://127.0.0.1:5107
```

The existing Angular development proxy targets that address. A local fetch endpoint is `http://127.0.0.1:5107/api/products`. In the Angular app use `fetch('/api/products')`. A publicly reachable API URL requires deployment of this API; the Neon hostname is a database endpoint, not an HTTP API.

The configuration guard rejects every other remote host/database combination. The only test exception is loopback port 55439 and database `saloon_test`.

## SQL and behavioral changes

- All migrated mixed-case schema identifiers are quoted explicitly.
- Boolean filters use PostgreSQL booleans. Dates and times use typed parameters/readers.
- Existing datetime2 values remain UTC wall-clock timestamps without timezone. Writes explicitly convert to that representation, and reads restore UTC `DateTime.Kind`. UTC defaults and updates use `clock_timestamp() AT TIME ZONE 'UTC'`.
- Offer inserts/updates use `RETURNING`; order items use PostgreSQL JSON aggregation with the existing response property names.
- Searches use case-insensitive literal substring matching (`strpos(lower(...), lower(@Search))`), so `%` and `_` are not wildcard operators. Owner email lookup and subscriber deletion remain case-insensitive.
- Paging uses `LIMIT/OFFSET`; counts retain the existing integer API response.
- Newsletter writes normalize email case and use atomic `ON CONFLICT DO NOTHING`.
- Order duplicate handling recognizes PostgreSQL SQLSTATE 23505. Orders and their items remain transactional.
- SQL Server-specific exceptions were replaced by Npgsql/PostgreSQL exceptions without exposing database details to clients.

No production database DDL is required for this application update. Existing SQL Server scripts in `dbscript/` are historical and must not be run against Neon. The `dbscript/postgresql/` scripts reproduce the migrated schema for a new, empty test database only; they deliberately contain no DROP/TRUNCATE or production seed data.

SQL Server collation is not globally emulated. Application search and email operations handle case explicitly. Other direct SQL comparisons retain PostgreSQL semantics. A different hosting machine must retain the existing ASP.NET Data Protection keys to decrypt existing protected MFA secrets and cookies; no keys or login credentials were changed here.

## Verification

```powershell
dotnet build beauty.slnx
dotnet run --project tests/Beauty.Api.SecurityChecks
dotnet run --project tests/Beauty.Persistence.Checks
dotnet run --project tests/Beauty.Persistence.Checks -- --read-only src/Presentation/Beauty.Api/appsettings.Local.json
```

The default repository checks are hardwired to `127.0.0.1:55439/saloon_test` and use synthetic data. They cannot be redirected to Neon with an environment variable. Initialize that isolated database with the two PostgreSQL schema scripts before running them. Repeated tests use unique record IDs.

On this workstation, the isolated test cluster was initialized at `/home/deepak/saloon-neon-app-test/data` and stopped after testing. To start it again:

```powershell
wsl -d Ubuntu -u deepak -- /opt/saloon-pg-test/usr/lib/postgresql/18/bin/pg_ctl -D /home/deepak/saloon-neon-app-test/data -l /home/deepak/saloon-neon-app-test/server.log -o "-p 55439 -h 127.0.0.1 -k /home/deepak/saloon-neon-app-test" start
```

Stop it after testing with the same `pg_ctl -D /home/deepak/saloon-neon-app-test/data stop` command. This test-only cluster uses local trust authentication and listens only on loopback; it contains synthetic fixtures, not production records.

The `--read-only` mode sets PostgreSQL's session default to read-only before testing the real migrated data. It exercises repositories without updating customer/admin records.

Verified on this workstation: 50 isolated repository assertions; 16 Neon read-only assertions; existing TOTP/recovery functional checks; release publish; public HTTP responses, unauthorized admin access, and invalid request validation. Temporary HTTP smoke testing used port 15107 with database writes disabled. Local credential files were absent from publish output. No deployment, shared application restart, or modification to another project was performed.
