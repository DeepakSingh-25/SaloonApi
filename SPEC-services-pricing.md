# Dynamic services and pricing

## Scope
- The eleven existing treatment IDs remain stable because public links and appointment requests use them.
- The owner can edit each treatment's display name, starting INR price, duration in minutes, and availability. Images, categories, and long descriptions remain in the Angular catalogue for this phase.
- Unavailable treatments are hidden from the public menu, pricing table, related treatments, and appointment selector. Existing appointment requests retain their original service ID.

## Storage and API
- `dbo.BeautyServices` in Saloon stores `Id`, `Name`, `Price`, `DurationMinutes`, `IsAvailable`, and `UpdatedAtUtc`. Apply `dbscript/005_BeautyServices.sql`; it seeds missing IDs only and never overwrites owner edits.
- `GET /api/services` returns available service settings for public display. `GET /api/admin/services` returns all rows, including unavailable treatments, behind full owner authentication.
- `PUT /api/admin/services/{id}` accepts `name`, `price`, `durationMinutes`, and `isAvailable`; requires the existing full admin cookie and XMLHttpRequest header. Unknown IDs return 404. Names are 2–120 characters, prices 0–1,000,000 INR with at most two decimals, and durations 5–600 minutes.
- Contact options list only available treatments plus the consultation option. Contact submission checks availability on the server at save time, so an old open form cannot request an unavailable treatment.

## Web behavior
- Home featured cards, Services list and pricing table, service details, and admin Services page read from the API. Prices are labelled starting prices and do not reserve a slot.
- Public pages show a clear unavailable/error state if services cannot be loaded; they do not show stale hardcoded prices.
- Admin edits update the row in place and show save errors. Products remain a separate static preview.

## Acceptance checks
- A signed-in owner can change a treatment name, starting price, duration, or availability on `/admin/services`; a refresh retains the saved values.
- Available treatments appear with current values on Home, Services, pricing, and details. Unavailable treatments disappear from those views and from contact options.
- A contact request for an unavailable treatment receives HTTP 400. Admin service endpoints reject unauthenticated requests.
- Both API and Angular production builds pass.
