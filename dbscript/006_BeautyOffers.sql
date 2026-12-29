IF OBJECT_ID(N'dbo.BeautyOffers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BeautyOffers (
        Id varchar(80) NOT NULL CONSTRAINT PK_BeautyOffers PRIMARY KEY,
        Title nvarchar(120) NOT NULL,
        Eyebrow nvarchar(80) NOT NULL,
        Description nvarchar(500) NOT NULL,
        ImageKey varchar(40) NOT NULL,
        StartsOn date NULL,
        EndsOn date NULL,
        IsActive bit NOT NULL CONSTRAINT DF_BeautyOffers_IsActive DEFAULT (1),
        SortOrder int NOT NULL CONSTRAINT DF_BeautyOffers_SortOrder DEFAULT (0),
        UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_BeautyOffers_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_BeautyOffers_Dates CHECK (StartsOn IS NULL OR EndsOn IS NULL OR StartsOn <= EndsOn),
        CONSTRAINT CK_BeautyOffers_Image CHECK (ImageKey IN ('bridal.jpg', 'hair.jpg', 'facial.jpg', 'beauty.jpg', 'nails.jpg', 'salon.jpg'))
    );
END;

MERGE dbo.BeautyOffers AS target
USING (VALUES
    ('bridal', N'The Bridal Beauty Ritual', N'FOR YOUR FOREVER MOMENT', N'Makeup, hair styling & a pre-bridal consultation.', 'bridal.jpg', 10),
    ('hair', N'The Hair Transformation', N'A FRESH CHAPTER', N'A fresh cut, signature styling & a nourishing hair spa.', 'hair.jpg', 20),
    ('skin', N'The Skin Reset Ritual', N'TIME TO GLOW', N'A soothing facial & a personal skincare consultation.', 'facial.jpg', 30),
    ('complete', N'The Complete Beauty Escape', N'ALL ABOUT YOU', N'Hair, skin & nails. A whole afternoon of self-care.', 'beauty.jpg', 40)
) AS source (Id, Title, Eyebrow, Description, ImageKey, SortOrder)
ON target.Id = source.Id
WHEN NOT MATCHED THEN
    INSERT (Id, Title, Eyebrow, Description, ImageKey, SortOrder)
    VALUES (source.Id, source.Title, source.Eyebrow, source.Description, source.ImageKey, source.SortOrder);
