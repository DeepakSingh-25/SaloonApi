# Dynamic website content

Every admin page reads and writes the Saloon database. This replaces the read-only previews described in `SPEC-admin.md`, and extends `SPEC-services-pricing.md` and `SPEC-offers.md`.

## Storage
Apply `dbscript/007_DynamicContent.sql` before deploying this API version. The file is UTF-8:
`sqlcmd -S 192.168.120.17 -d Saloon -E -C -b -I -f 65001 -i dbscript/007_DynamicContent.sql`

It can be run again safely and never overwrites owner edits. It extends `BeautyServices` and adds `BeautyProducts`, `GalleryPhotos`, `SiteImages` (uploaded photos) and `SiteContent` (one row per editable text, link or photo, with its admin label and rules).

A deleted service from the original eleven returns if script 005 is run again.

Then apply `dbscript/008_NewsletterAndBooking.sql` the same way: newsletter sign-ups, weekly closing day and tab titles.

Then apply `dbscript/009_ProductOrders.sql` the same way: `ProductOrders` and `ProductOrderItems`.

Then apply `dbscript/010_MoreContent.sql` the same way: treatment details page text, and more review, question and specialist slots.

## API
- Public: `POST /api/newsletter` (10 per IP every five minutes). Owner: `GET /api/admin/subscribers`, `DELETE /api/admin/subscribers/{email}`.
- Public: `POST /api/orders` (10 per IP every five minutes). Prices come from the database; a changed price or unavailable product returns 409. Repeating a `requestId` returns the first order.
- Owner: `GET /api/admin/orders?page=&search=`, `PUT /api/admin/orders/{reference}` (status and private notes).
- Bookings on the weekday in `booking.closed` are refused.
- Public: `GET /api/services`, `/api/products`, `/api/gallery`, `/api/content`, `/api/images/{name}`.
- Owner: `GET`/`POST /api/admin/{services|products|gallery}`, `PUT`/`DELETE /api/admin/{services|products|gallery}/{id}`, `DELETE /api/admin/offers/{id}`.
- Owner: `GET`/`PUT /api/admin/content` (send only changed keys; all are saved or none).
- Owner: `GET`/`POST /api/admin/images`, `DELETE /api/admin/images/{name}`. Uploads are JPG, PNG or WebP up to 5 MB. A photo in use cannot be deleted (409).
- Booking arrival times run every half hour between `booking.first` and `booking.last`.

## Boundaries
The API accepts only the databases `Saloon` and `Saloon_Test` (for throwaway checks). Button labels and form messages stay in the Angular project. No newsletter emails are sent. The shopping bag stays in the visitor's browser until an order is placed. No online payment is taken, stock is not tracked, and no order emails are sent.
