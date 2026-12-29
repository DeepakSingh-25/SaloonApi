# Contact appointment request

## Objective
The Angular `/contact` form submits a preferred appointment request to the Beauty API. The request is stored in SQL Server database `Saloon` and receives a reference. Submission is not a confirmed booking.

## Contract
- `GET /api/contact/options` returns available treatment IDs and current names from `dbo.BeautyServices`, plus the consultation option and half-hour arrival slots from 10:00 through 18:00, in `Asia/Kolkata`.
- `POST /api/contact/requests` accepts `customerName`, `mobile`, `email`, `service`, `date` (`yyyy-MM-dd`), `time` (`HH:mm`), and optional `requirements`.
- Success returns HTTP 201 with `reference`, `status: "Pending"`, and `createdAtUtc`.
- Invalid input returns HTTP 400 with `error`. An unavailable service or slot is invalid. Date/time must be in the future in India Standard Time. Name length 2–100, email length at most 254, notes at most 1000, and Indian mobile number are validated on server.
- Database or network failures return HTTP 503. The form keeps user input so it can be retried. Disable submit while a request is in flight to prevent accidental duplicate clicks.

## Storage and configuration
- Run `dbscript/001_ContactRequests.sql` and `dbscript/005_BeautyServices.sql` against `Saloon`. They create the request and service tables; the service migration seeds missing treatments without overwriting admin edits.
- API connection string is supplied as `ConnectionStrings__Saloon` at runtime. It must name database `Saloon`. No GST database or secret is included in source.
- Angular development proxy forwards `/api` to the local API. Production hosting must route `/api` to the Beauty API on the same origin or configure its reverse proxy accordingly.
- Public POST accepts untrusted input. Server revalidates all fields and uses parameterized SQL. No external message is sent.

## Commands
- SQL setup: `sqlcmd -S 192.168.120.17 -d Saloon -E -C -i dbscript/001_ContactRequests.sql`
- API build: `dotnet build beauty.slnx`
- API run: `dotnet run --project src/Presentation/Beauty.Api --urls http://127.0.0.1:5107`
- Web build: `npm run build`
- Web dev: `npm start`

## Structure and style
Domain holds the request model. Application owns input validation and the repository contract. Persistence uses `Microsoft.Data.SqlClient`. Presentation exposes HTTP endpoints. Angular owns form feedback and keeps page layout. C# uses PascalCase types and camelCase JSON. TypeScript uses existing standalone component and signals.

## Verification
Build both projects. GET returns options. POST valid request returns 201, and SQL query confirms the same reference in `Saloon`. Invalid POST returns 400 and does not insert. The browser displays the saved reference and still works after refreshing the page.
