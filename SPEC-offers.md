# Dynamic offers

## Objective and scope
- The owner manages Home page offers from `/admin/offers`: create an offer, edit its title, short label, details, image, start and end dates, and active status.
- The four current Home cards are seeded once into `Saloon`. The migration never overwrites later owner edits. Existing offers have open dates until the owner sets a window.
- An offer appears publicly only when active and today's date in `Asia/Kolkata` falls within its inclusive start/end dates. Either date may be empty for an open-ended window. Inactive, upcoming, and expired offers remain visible in admin.
- Offers are inquiries, not checkout, confirmed bookings, or automatic discounts. An offer link opens `/contact` with consultation selected and a note naming the offer.

## Data and API
- `dbo.BeautyOffers`: `Id`, `Title`, `Eyebrow`, `Description`, `ImageKey`, nullable `StartsOn`/`EndsOn`, `IsActive`, `SortOrder`, `UpdatedAtUtc`.
- `GET /api/offers` returns only currently visible offers in display order. `GET /api/admin/offers` returns all offers. `POST /api/admin/offers` creates one and `PUT /api/admin/offers/{id}` updates one. Admin endpoints use existing full owner authentication and XMLHttpRequest protection.
- Validate trimmed title (2–120 characters), label (2–80), description (5–500), image from the approved local assets, real ISO dates, and start no later than end. Unknown IDs return 404. No public endpoint writes data.
- Database migration: `dbscript/006_BeautyOffers.sql`. The API connection must target `Saloon`.

## Web behavior
- Home requests public offers and renders current cards, optional date range, loading/error/empty states. The existing theme and responsive grid remain.
- Admin Offers shows all rows with search, counts and status (Live, Scheduled, Expired, Inactive), an editor, and a create form. Save feedback and errors remain visible.
- Contact uses the public offer list to prefill the consultation inquiry for a valid offer ID; old package query links continue to work.
- Admin dashboard offer count comes from the API, rather than a fixed four.

## Verification and boundaries
- Build: `dotnet build beauty.slnx` in `beauty-studio-api`; `npm run build` in `beauty-studio-angular`.
- Check public API returns four seeded offers and unauthenticated admin API returns 401. Check Home renders four cards from the API and contact offer links prefill an inquiry.
- Owner save should persist through refresh, and deactivation/date changes should remove the card from Home while preserving it in admin.
- No Git changes, no payment flow, and no image upload in this feature.
