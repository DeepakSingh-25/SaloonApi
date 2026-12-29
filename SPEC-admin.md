# Sole-owner admin panel

## Sign-in

- Only the email configured in `Admin:OwnerEmail` can sign in. The API also requires exactly one row in `dbo.AdminUsers`; HTTP signup remains disabled.
- The owner signs in with the existing password and then enters a fixed six-digit security code. No authenticator setup is needed.
- The code is stored as a salted PBKDF2-SHA256 hash in `Admin:CodeSalt` and `Admin:CodeHash`. Keep application settings private. Rotate the code if it is disclosed.
- Login and code verification share a rate limit of five attempts per IP every five minutes. A password-only cookie cannot access the admin dashboard or requests.
- Full admin cookies last two hours. Every protected request checks that the owner account is still the only admin row.

## API

- `POST /api/admin/login`: password check and pending cookie.
- `POST /api/admin/mfa/verify`: fixed code check and full cookie. The endpoint name remains for compatibility.
- `GET /api/admin/me`, `GET /api/admin/requests?page=1&search=...`: full cookie required.
- `PUT /api/admin/requests/{reference}`: full cookie required; accepts `status` (`Pending`, `Confirmed`, `Completed`, `Cancelled`), optional `internalNotes` (up to 1000 characters), and paired `confirmedDate` / `confirmedTime`. Confirmed and completed requests require both confirmation fields. Confirmed dates cannot be in the past in India Standard Time.
- `POST /api/admin/logout`: signs out.
- All admin POST endpoints require `X-Requested-With: XMLHttpRequest`. Admin endpoints reject non-HTTPS requests except localhost and return `Cache-Control: no-store`.

## Dashboard

- Apply `dbscript/004_AdminRequestManagement.sql` to Saloon before deploying the updated API. It adds nullable internal notes, confirmed date/time and update timestamp columns.
- Appointment requests load from Saloon, newest first, with server-side search and pagination. The owner can update status, private notes, and confirmed visit time from each request card. The visitor's preferred slot stays visible separately. Saving a confirmation does not send an email or SMS to the visitor.
- Overview shows the request total plus static website content counts. Services, products, gallery, offers and website content pages are read-only previews.
