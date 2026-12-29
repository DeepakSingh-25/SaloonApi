IF OBJECT_ID(N'dbo.BeautyServices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BeautyServices (
        Id varchar(80) NOT NULL CONSTRAINT PK_BeautyServices PRIMARY KEY,
        Name nvarchar(120) NOT NULL,
        Price decimal(10,2) NOT NULL,
        DurationMinutes smallint NOT NULL,
        IsAvailable bit NOT NULL CONSTRAINT DF_BeautyServices_IsAvailable DEFAULT (1),
        UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_BeautyServices_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_BeautyServices_Price CHECK (Price >= 0 AND Price <= 1000000),
        CONSTRAINT CK_BeautyServices_Duration CHECK (DurationMinutes BETWEEN 5 AND 600)
    );
END;

MERGE dbo.BeautyServices AS target
USING (VALUES
    ('hair-styling', N'Signature Hair Styling', 1200.00, 60),
    ('hair-cutting', N'Cut & Personalise', 900.00, 45),
    ('hair-coloring', N'Colour, Beautifully', 3500.00, 150),
    ('bridal-makeup', N'The Roselle Bride', 12000.00, 180),
    ('party-makeup', N'An Evening to Remember', 3500.00, 90),
    ('facial-skincare', N'The Signature Glow Facial', 2200.00, 60),
    ('waxing', N'Smooth & Soft', 600.00, 30),
    ('manicure-pedicure', N'The Hands & Feet Ritual', 1500.00, 75),
    ('nail-art', N'Little Works of Art', 1200.00, 60),
    ('hair-spa', N'The Silky Hair Ritual', 1800.00, 75),
    ('body-spa', N'The Unwind Ritual', 2800.00, 90)
) AS source (Id, Name, Price, DurationMinutes)
ON target.Id = source.Id
WHEN NOT MATCHED THEN
    INSERT (Id, Name, Price, DurationMinutes, IsAvailable)
    VALUES (source.Id, source.Name, source.Price, source.DurationMinutes, 1);
