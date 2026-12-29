-- Newsletter sign-ups, weekly closing day and browser tab titles.
-- This file is UTF-8. Run after 007: sqlcmd -S <server> -d Saloon -E -C -b -I -f 65001 -i dbscript/008_NewsletterAndBooking.sql
-- Safe to run more than once: never overwrites owner edits.
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
IF OBJECT_ID(N'dbo.NewsletterSubscribers', N'U') IS NULL
    CREATE TABLE dbo.NewsletterSubscribers (
        Email nvarchar(254) NOT NULL CONSTRAINT PK_NewsletterSubscribers PRIMARY KEY,
        CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_NewsletterSubscribers_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
GO
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.CK_SiteContent_Kind', N'C') IS NOT NULL
    ALTER TABLE dbo.SiteContent DROP CONSTRAINT CK_SiteContent_Kind;
ALTER TABLE dbo.SiteContent ADD CONSTRAINT CK_SiteContent_Kind
    CHECK (Kind IN ('text', 'lines', 'image', 'url', 'email', 'phone', 'time', 'day'));
COMMIT;
GO
INSERT dbo.SiteContent (ContentKey, Page, Section, Label, Kind, MaxLength, IsRequired, SortOrder, Value)
SELECT s.ContentKey, s.Page, s.Section, s.Label, s.Kind, s.MaxLength, s.IsRequired, s.SortOrder, s.Value
FROM (VALUES
    ('booking.closed', N'Studio details', N'Booking times', N'Weekly closing day', 'day', 9, 0, 5000, N''),
    ('title.home', N'Home', N'Browser tab', N'Tab title', 'text', 100, 1, 5010, N'Roselle — Beauty, in your own way.'),
    ('title.about', N'Our story', N'Browser tab', N'Tab title', 'text', 100, 1, 5020, N'Our Story — Roselle Beauty Studio'),
    ('title.services', N'Services', N'Browser tab', N'Tab title', 'text', 100, 1, 5030, N'Beauty Treatments & Pricing — Roselle'),
    ('title.products', N'Products', N'Browser tab', N'Tab title', 'text', 100, 1, 5040, N'The Beauty Edit — Roselle'),
    ('title.contact', N'Contact', N'Browser tab', N'Tab title', 'text', 100, 1, 5050, N'Book Your Beauty Ritual — Roselle')
) AS s (ContentKey, Page, Section, Label, Kind, MaxLength, IsRequired, SortOrder, Value)
WHERE NOT EXISTS (SELECT 1 FROM dbo.SiteContent c WHERE c.ContentKey = s.ContentKey);
GO
