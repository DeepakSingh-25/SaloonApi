-- Makes services, products, gallery, images and website text editable from the admin panel.
-- This file is UTF-8. Run: sqlcmd -S <server> -d Saloon -E -C -b -I -f 65001 -i dbscript/007_DynamicContent.sql
-- Safe to run more than once: seeds missing rows only and never overwrites owner edits.
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
IF COL_LENGTH('dbo.BeautyServices', 'GroupName') IS NULL
    ALTER TABLE dbo.BeautyServices ADD
        GroupName nvarchar(40) NOT NULL CONSTRAINT DF_BeautyServices_GroupName DEFAULT (N''),
        Category nvarchar(80) NOT NULL CONSTRAINT DF_BeautyServices_Category DEFAULT (N''),
        ImageKey varchar(40) NOT NULL CONSTRAINT DF_BeautyServices_ImageKey DEFAULT ('beauty.jpg'),
        ImageAlt nvarchar(200) NOT NULL CONSTRAINT DF_BeautyServices_ImageAlt DEFAULT (N''),
        Description nvarchar(500) NOT NULL CONSTRAINT DF_BeautyServices_Description DEFAULT (N''),
        Detail nvarchar(2000) NOT NULL CONSTRAINT DF_BeautyServices_Detail DEFAULT (N''),
        Benefits nvarchar(2000) NOT NULL CONSTRAINT DF_BeautyServices_Benefits DEFAULT (N''),
        Steps nvarchar(2000) NOT NULL CONSTRAINT DF_BeautyServices_Steps DEFAULT (N''),
        IsFeatured bit NOT NULL CONSTRAINT DF_BeautyServices_IsFeatured DEFAULT (0),
        SortOrder int NOT NULL CONSTRAINT DF_BeautyServices_SortOrder DEFAULT (0);
GO
UPDATE dbo.BeautyServices SET GroupName = N'Hair', Category = N'Hair Styling', ImageKey = 'hair.jpg', ImageAlt = N'Professional hairstyling in a beauty studio',
    Description = N'Soft waves, a polished blow-dry, or a beautiful updo. A finishing touch that feels entirely you.',
    Detail = N'Whether you are getting ready for an occasion or simply making time for yourself, we begin with a conversation about your hair, your plans, and the way you like to wear it. Your stylist creates a finish that complements your features and feels comfortable all day.',
    Benefits = N'A look tailored to your hair texture and occasion' + NCHAR(10) + N'Careful heat styling and a polished finish' + NCHAR(10) + N'Simple tips to keep your style looking its best',
    Steps = N'A quick consultation to understand your preferred look.' + NCHAR(10) + N'Hair preparation and styling with suitable products.' + NCHAR(10) + N'Finishing touches and easy aftercare advice.',
    IsFeatured = 1, SortOrder = 10
WHERE Id = 'hair-styling' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Hair', Category = N'Hair Cutting', ImageKey = 'hair.jpg', ImageAlt = N'Hair being professionally shaped and styled',
    Description = N'Thoughtful shaping and fresh movement, designed around your face and everyday routine.',
    Detail = N'A good cut should look beautiful beyond your salon visit. We talk through your preferences, texture, and styling habits before shaping your hair with a considered, wearable finish.',
    Benefits = N'A shape that works with your natural texture' + NCHAR(10) + N'A consultation before any length is removed' + NCHAR(10) + N'Practical home-styling advice',
    Steps = N'Discuss length, shape, and maintenance preferences.' + NCHAR(10) + N'Cleanse, cut, and refine the shape.' + NCHAR(10) + N'Style the finished look and discuss upkeep.',
    IsFeatured = 0, SortOrder = 20
WHERE Id = 'hair-cutting' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Hair', Category = N'Hair Coloring', ImageKey = 'hair.jpg', ImageAlt = N'Glossy styled hair with soft highlights',
    Description = N'Subtle dimension or a fresh new shade, with a personalised colour consultation.',
    Detail = N'Explore colour that feels like a natural extension of your style. We assess your hair history and desired result, explain the process, and agree on a plan before beginning. Final pricing depends on hair length and the chosen technique.',
    Benefits = N'A shade consultation before treatment' + NCHAR(10) + N'Colour planned around your starting shade' + NCHAR(10) + N'An aftercare routine for coloured hair',
    Steps = N'Review your colour history and arrange a patch test where required.' + NCHAR(10) + N'Agree on colour placement, treatment plan, and final price.' + NCHAR(10) + N'Apply colour, rinse, and finish with personalised care advice.',
    IsFeatured = 0, SortOrder = 30
WHERE Id = 'hair-coloring' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Makeup', Category = N'Bridal Makeup', ImageKey = 'bridal.jpg', ImageAlt = N'Elegant bridal makeup portrait',
    Description = N'A considered bridal look, from luminous skin to the smallest finishing detail.',
    Detail = N'Your wedding look should still feel like you. We explore your outfit, jewellery, preferred finish, and celebration plans to create a cohesive bridal look. A trial and additional wedding events can be discussed separately.',
    Benefits = N'An individual consultation around your celebration' + NCHAR(10) + N'Makeup selected for your preferred finish' + NCHAR(10) + N'A calm, unhurried preparation experience',
    Steps = N'Share your inspiration, schedule, and outfit details.' + NCHAR(10) + N'Prepare the skin and build your agreed makeup look.' + NCHAR(10) + N'Refine the final details and review touch-up needs.',
    IsFeatured = 1, SortOrder = 40
WHERE Id = 'bridal-makeup' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Makeup', Category = N'Party Makeup', ImageKey = 'hero.jpg', ImageAlt = N'Beauty portrait with polished evening makeup',
    Description = N'Soft glamour or a little drama. Occasion makeup with an effortless finish.',
    Detail = N'From an intimate dinner to a special celebration, enjoy a makeup look that suits the mood. We work with your preferred coverage, colours, and comfort level to create your occasion look.',
    Benefits = N'A look that complements your outfit' + NCHAR(10) + N'Coverage and colour selected with you' + NCHAR(10) + N'A finish designed for your occasion',
    Steps = N'Choose the mood, finish, and colour palette together.' + NCHAR(10) + N'Prepare skin and apply your makeup.' + NCHAR(10) + N'Complete the look and share touch-up tips.',
    IsFeatured = 0, SortOrder = 50
WHERE Id = 'party-makeup' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Skin & Body', Category = N'Facial and Skincare', ImageKey = 'facial.jpg', ImageAlt = N'A relaxing professional facial treatment',
    Description = N'A slow, soothing facial ritual for refreshed, soft, beautifully cared-for skin.',
    Detail = N'A little time to pause, and a little more attention to your skin. This facial combines a gentle cleanse, a suitable exfoliation step, a relaxing massage, and a finishing mask selected after a skin consultation. This is a cosmetic treatment; let us know about sensitivities before your visit.',
    Benefits = N'A considered routine for your skin preferences' + NCHAR(10) + N'A gentle cleansing and moisturising ritual' + NCHAR(10) + N'Time to relax in a quiet treatment setting',
    Steps = N'Discuss your skincare routine, sensitivities, and comfort.' + NCHAR(10) + N'Cleanse and gently exfoliate where suitable, followed by massage.' + NCHAR(10) + N'Apply a tailored mask, moisturiser, and daytime sun protection.',
    IsFeatured = 1, SortOrder = 60
WHERE Id = 'facial-skincare' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Skin & Body', Category = N'Waxing', ImageKey = 'waxing.jpg', ImageAlt = N'Professional leg waxing in a beauty studio',
    Description = N'Considered hair removal with attention to skin comfort and hygienic preparation.',
    Detail = N'Choose the area you would like treated during your consultation. We review skin sensitivities and your recent routine, prepare the area, and finish with soothing care. Pricing varies with the selected area.',
    Benefits = N'A consultation about your skin sensitivities' + NCHAR(10) + N'Hygienic preparation and careful application' + NCHAR(10) + N'Clear instructions for post-treatment care',
    Steps = N'Discuss the treatment area and any skin sensitivities.' + NCHAR(10) + N'Prepare the skin and remove hair with a suitable wax.' + NCHAR(10) + N'Apply finishing care and explain aftercare.',
    IsFeatured = 0, SortOrder = 70
WHERE Id = 'waxing' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Nails', Category = N'Manicure and Pedicure', ImageKey = 'nails.jpg', ImageAlt = N'Beautifully manicured nails with soft polish',
    Description = N'Beautifully shaped nails, softened skin, and your perfect shade of polish.',
    Detail = N'Give your hands and feet a thoughtful refresh. A cleansing soak, careful nail shaping, cuticle care, and moisturising massage are followed by the polish shade you choose.',
    Benefits = N'Neatly shaped, polished nails' + NCHAR(10) + N'Moisturising care for hands and feet' + NCHAR(10) + N'A relaxed ritual with your choice of colour',
    Steps = N'Choose your nail shape and preferred polish.' + NCHAR(10) + N'Soak, tidy, and shape nails with careful cuticle work.' + NCHAR(10) + N'Enjoy a moisturising massage and fresh polish.',
    IsFeatured = 1, SortOrder = 80
WHERE Id = 'manicure-pedicure' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Nails', Category = N'Nail Art', ImageKey = 'nails.jpg', ImageAlt = N'Delicate pink nail art detail',
    Description = N'From barely-there details to statement nails, a tiny canvas for your personality.',
    Detail = N'Bring your inspiration or explore an understated design with your nail artist. We agree on the finish, detail, and price before creating your set. Complex designs and extensions are quoted separately.',
    Benefits = N'A design consultation before your appointment begins' + NCHAR(10) + N'Colours and details tailored to your taste' + NCHAR(10) + N'Aftercare guidance for your selected finish',
    Steps = N'Select your design, colour palette, and finish.' + NCHAR(10) + N'Prepare and shape the nails.' + NCHAR(10) + N'Create the artwork and seal the finished design.',
    IsFeatured = 0, SortOrder = 90
WHERE Id = 'nail-art' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Hair', Category = N'Hair Spa', ImageKey = 'hair-spa.jpg', ImageAlt = N'A relaxing professional hair wash and conditioning ritual',
    Description = N'A deeply relaxing wash, conditioning treatment, and scalp massage.',
    Detail = N'Make space for a slower hair-care ritual. Your stylist selects a conditioning treatment for your hair, followed by a relaxing scalp massage and a simple finish. Tell us about scalp sensitivities during your consultation.',
    Benefits = N'Conditioning tailored to your hair texture' + NCHAR(10) + N'A relaxing scalp massage' + NCHAR(10) + N'Softer, more manageable-feeling lengths',
    Steps = N'Discuss hair texture, your routine, and any sensitivities.' + NCHAR(10) + N'Cleanse and apply the selected conditioning treatment.' + NCHAR(10) + N'Massage, rinse, and finish your hair.',
    IsFeatured = 0, SortOrder = 100
WHERE Id = 'hair-spa' AND GroupName = N'';
UPDATE dbo.BeautyServices SET GroupName = N'Skin & Body', Category = N'Body Spa', ImageKey = 'body-spa.jpg', ImageAlt = N'A relaxing professional body massage',
    Description = N'A gentle body-care ritual with time to slow down and reconnect with yourself.',
    Detail = N'A quiet appointment dedicated to comfort and cosmetic body care. We tailor the pressure and products to your preferences, combining gentle exfoliation where suitable with a relaxing massage and moisturising finish.',
    Benefits = N'A quiet, unhurried treatment experience' + NCHAR(10) + N'Pressure and products adapted to your comfort' + NCHAR(10) + N'A soft, moisturised skin finish',
    Steps = N'Discuss comfort, pressure, and product preferences.' + NCHAR(10) + N'Enjoy gentle exfoliation where suitable and a relaxing massage.' + NCHAR(10) + N'Finish with moisturising care and time to unwind.',
    IsFeatured = 0, SortOrder = 110
WHERE Id = 'body-spa' AND GroupName = N'';
GO
IF OBJECT_ID(N'dbo.BeautyProducts', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.BeautyProducts (
        Id varchar(80) NOT NULL CONSTRAINT PK_BeautyProducts PRIMARY KEY,
        Name nvarchar(120) NOT NULL,
        Category nvarchar(40) NOT NULL,
        Size nvarchar(40) NOT NULL,
        Price decimal(10,2) NOT NULL,
        Description nvarchar(500) NOT NULL,
        ImageKey varchar(40) NOT NULL,
        IsAvailable bit NOT NULL CONSTRAINT DF_BeautyProducts_IsAvailable DEFAULT (1),
        SortOrder int NOT NULL CONSTRAINT DF_BeautyProducts_SortOrder DEFAULT (0),
        UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_BeautyProducts_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_BeautyProducts_Price CHECK (Price >= 0 AND Price <= 1000000)
    );
    INSERT dbo.BeautyProducts (Id, Name, Category, Size, Price, Description, ImageKey, SortOrder) VALUES
        ('rose-serum', N'Rose Dew Serum', N'Skincare', N'30 ml', 1290, N'A light, dewy finish for your everyday skincare ritual.', 'product-serum.jpg', 10),
        ('cloud-cream', N'Soft Cloud Cream', N'Skincare', N'50 g', 1490, N'A comforting moisturiser for soft, supple-feeling skin.', 'product-cream.jpg', 20),
        ('silk-hair-oil', N'Silk Finish Hair Oil', N'Hair Care', N'50 ml', 990, N'A finishing oil to smooth flyaways and add a little shine.', 'product-oil.jpg', 30),
        ('rose-lip-colour', N'Petal Kiss Lip Colour', N'Makeup', N'3.5 g', 790, N'A soft rose shade with a creamy, comfortable finish.', 'product-lipstick.jpg', 40),
        ('night-serum', N'Evening Glow Serum', N'Skincare', N'30 ml', 1590, N'An indulgent finishing step for your evening routine.', 'product-serum.jpg', 50),
        ('hair-mask', N'Sunday Hair Masque', N'Hair Care', N'200 g', 1190, N'A weekly conditioning ritual for silky-feeling lengths.', 'product-cream.jpg', 60),
        ('beauty-oil', N'Everyday Beauty Oil', N'Beauty Essentials', N'50 ml', 890, N'A versatile finishing oil for a moment of everyday care.', 'product-oil.jpg', 70),
        ('nude-lip-colour', N'Bare Bloom Lip Colour', N'Makeup', N'3.5 g', 790, N'An understated nude shade made for effortless looks.', 'product-lipstick.jpg', 80);
END;
GO
IF OBJECT_ID(N'dbo.GalleryPhotos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.GalleryPhotos (
        Id varchar(80) NOT NULL CONSTRAINT PK_GalleryPhotos PRIMARY KEY,
        Title nvarchar(120) NOT NULL,
        Category nvarchar(40) NOT NULL,
        ImageAlt nvarchar(200) NOT NULL,
        ImageKey varchar(40) NOT NULL,
        IsTall bit NOT NULL CONSTRAINT DF_GalleryPhotos_IsTall DEFAULT (0),
        IsVisible bit NOT NULL CONSTRAINT DF_GalleryPhotos_IsVisible DEFAULT (1),
        SortOrder int NOT NULL CONSTRAINT DF_GalleryPhotos_SortOrder DEFAULT (0),
        UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_GalleryPhotos_UpdatedAtUtc DEFAULT SYSUTCDATETIME()
    );
    INSERT dbo.GalleryPhotos (Id, Title, Category, ImageAlt, ImageKey, IsTall, SortOrder) VALUES
        ('bridal', N'Bridal beauty', N'Bridal', N'Elegant bridal makeup with beautifully defined eyes', 'bridal.jpg', 1, 10),
        ('hair', N'Beautiful hair', N'Hair', N'Professional hair styling with a polished finish', 'hair.jpg', 0, 20),
        ('beauty', N'Your natural glow', N'Beauty', N'Skincare serum being applied for a beauty ritual', 'beauty.jpg', 1, 30),
        ('skin', N'Skin rituals', N'Skincare', N'A relaxing professional facial treatment', 'facial.jpg', 0, 40),
        ('nails', N'The finishing touch', N'Nails', N'Carefully finished nail art in soft tones', 'nails.jpg', 0, 50),
        ('salon', N'A place to unwind', N'Our space', N'Warm, welcoming beauty studio interior', 'salon.jpg', 0, 60);
END;
GO
-- Uploaded photos. Names start with "u-"; the original photos stay with the website files.
IF OBJECT_ID(N'dbo.SiteImages', N'U') IS NULL
    CREATE TABLE dbo.SiteImages (
        Name varchar(40) NOT NULL CONSTRAINT PK_SiteImages PRIMARY KEY,
        ContentType varchar(20) NOT NULL,
        Data varbinary(max) NOT NULL,
        CreatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_SiteImages_CreatedAtUtc DEFAULT SYSUTCDATETIME()
    );
GO
-- Every editable text, link and photo on the public pages, with the label the admin panel shows for it.
IF OBJECT_ID(N'dbo.SiteContent', N'U') IS NULL
    CREATE TABLE dbo.SiteContent (
        ContentKey varchar(60) NOT NULL CONSTRAINT PK_SiteContent PRIMARY KEY,
        Page nvarchar(40) NOT NULL,
        Section nvarchar(80) NOT NULL,
        Label nvarchar(80) NOT NULL,
        Kind varchar(10) NOT NULL,
        MaxLength int NOT NULL,
        IsRequired bit NOT NULL,
        SortOrder int NOT NULL,
        Value nvarchar(2000) NOT NULL,
        UpdatedAtUtc datetime2(3) NOT NULL CONSTRAINT DF_SiteContent_UpdatedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT CK_SiteContent_Kind CHECK (Kind IN ('text', 'lines', 'image', 'url', 'email', 'phone', 'time'))
    );
GO
INSERT dbo.SiteContent (ContentKey, Page, Section, Label, Kind, MaxLength, IsRequired, SortOrder, Value)
SELECT s.ContentKey, s.Page, s.Section, s.Label, s.Kind, s.MaxLength, s.IsRequired, s.SortOrder, s.Value
FROM (VALUES
    ('brand.logo', N'Studio details', N'Brand', N'Logo text', 'text', 24, 1, 10, N'roselle'),
    ('brand.tagline', N'Studio details', N'Brand', N'Line under the logo', 'text', 40, 1, 20, N'BEAUTY STUDIO'),
    ('brand.name', N'Studio details', N'Brand', N'Full studio name', 'text', 80, 1, 30, N'Roselle Beauty Studio'),
    ('contact.address', N'Studio details', N'Contact details', N'Address', 'lines', 300, 1, 40, N'24 Rose Lane, Indiranagar' + NCHAR(10) + N'Bengaluru, Karnataka 560038'),
    ('contact.phone', N'Studio details', N'Contact details', N'Phone', 'text', 30, 1, 50, N'+91 00000 00000'),
    ('contact.whatsapp', N'Studio details', N'Contact details', N'WhatsApp number (with country code)', 'phone', 20, 0, 60, N''),
    ('contact.email', N'Studio details', N'Contact details', N'Email', 'email', 254, 1, 70, N'hello@roselle.example'),
    ('contact.hours', N'Studio details', N'Contact details', N'Opening hours', 'text', 120, 1, 80, N'Every day · 10:00 AM–7:00 PM'),
    ('contact.note', N'Studio details', N'Contact details', N'Small note next to these details', 'text', 300, 0, 90, N'Illustrative studio details · replace before launch'),
    ('contact.map', N'Studio details', N'Contact details', N'Google Maps link', 'url', 500, 0, 100, N''),
    ('contact.instagram', N'Studio details', N'Contact details', N'Instagram link', 'url', 300, 0, 110, N''),
    ('contact.facebook', N'Studio details', N'Contact details', N'Facebook link', 'url', 300, 0, 120, N''),
    ('booking.first', N'Studio details', N'Booking times', N'First arrival time', 'time', 5, 1, 130, N'10:00'),
    ('booking.last', N'Studio details', N'Booking times', N'Last arrival time', 'time', 5, 1, 140, N'18:00'),
    ('footer.text', N'Studio details', N'Footer', N'Text under the logo', 'lines', 300, 1, 150, N'A little care. A little confidence.' + NCHAR(10) + N'A beautiful moment, just for you.'),
    ('newsletter.title', N'Studio details', N'Footer', N'Newsletter heading', 'text', 200, 1, 160, N'A little beauty in your inbox'),
    ('newsletter.text', N'Studio details', N'Footer', N'Newsletter text', 'text', 200, 1, 170, N'New rituals, studio notes & lovely little offers.'),
    ('footer.line', N'Studio details', N'Footer', N'Text after the copyright', 'text', 200, 1, 180, N'A little luxury, every day.'),
    ('footer.note', N'Studio details', N'Footer', N'Last line on the right', 'text', 300, 0, 190, N'Demo studio · Made with care'),
    ('home.hero.title', N'Home', N'Top banner', N'Heading (one line each; the second line is coloured)', 'lines', 120, 1, 200, N'Redefine Your' + NCHAR(10) + N'Beauty' + NCHAR(10) + N'Inside & Out'),
    ('home.hero.text', N'Home', N'Top banner', N'Text', 'lines', 400, 1, 210, N'Experience luxurious beauty treatments crafted to enhance your natural radiance, self-confidence, and timeless elegance.'),
    ('home.hero.image', N'Home', N'Top banner', N'Photo', 'image', 40, 1, 220, N'hero.jpg'),
    ('home.hero.points', N'Home', N'Top banner', N'Short points (one per line)', 'lines', 300, 1, 230, N'Hair care & styling' + NCHAR(10) + N'Skin rejuvenation' + NCHAR(10) + N'Waxing & body treatments' + NCHAR(10) + N'Facials & skincare'),
    ('home.services.title', N'Home', N'Treatments', N'Heading', 'text', 200, 1, 240, N'Treatments and starting prices'),
    ('home.about.title', N'Home', N'About the studio', N'Heading', 'lines', 150, 1, 250, N'Where Elegance' + NCHAR(10) + N'Meets Expertise.'),
    ('home.about.intro', N'Home', N'About the studio', N'Lead text', 'lines', 300, 1, 260, N'Your beauty is uniquely yours.' + NCHAR(10) + N'We’re here to help it bloom.'),
    ('home.about.text', N'Home', N'About the studio', N'Paragraphs (one per line)', 'lines', 1500, 1, 270, N'Welcome to a softer approach to self-care. Roselle is a beauty studio concept built around thoughtful treatments, personal attention, and the simple pleasure of taking time for yourself.' + NCHAR(10) + N'From a fresh new look to a moment of calm, every detail is designed to make you feel comfortable, listened to, and beautifully at ease.'),
    ('home.about.points', N'Home', N'About the studio', N'Short points (one per line)', 'lines', 200, 1, 280, N'Thoughtful beauty rituals' + NCHAR(10) + N'Care tailored to you'),
    ('home.about.image1', N'Home', N'About the studio', N'Large photo', 'image', 40, 1, 290, N'salon.jpg'),
    ('home.about.image2', N'Home', N'About the studio', N'Small photo', 'image', 40, 1, 300, N'beauty.jpg'),
    ('home.expect.title', N'Home', N'What to expect', N'Heading', 'text', 200, 1, 310, N'What to expect at Roselle'),
    ('home.expect.text', N'Home', N'What to expect', N'Text', 'text', 200, 1, 320, N'Considered care, from your first hello to your final reveal.'),
    ('home.expect.1.title', N'Home', N'What to expect', N'Card 1 title', 'text', 200, 1, 330, N'Certified Professionals'),
    ('home.expect.1.text', N'Home', N'What to expect', N'Card 1 text', 'lines', 1000, 1, 340, N'Our studio vision puts skilled, attentive beauty professionals at the heart of every visit.'),
    ('home.expect.2.title', N'Home', N'What to expect', N'Card 2 title', 'text', 200, 1, 350, N'Relaxing Ambience'),
    ('home.expect.2.text', N'Home', N'What to expect', N'Card 2 text', 'lines', 1000, 1, 360, N'A gentle pause in your day, with a calm atmosphere and comfort in every detail.'),
    ('home.expect.3.title', N'Home', N'What to expect', N'Card 3 title', 'text', 200, 1, 370, N'Premium Beauty Products'),
    ('home.expect.3.text', N'Home', N'What to expect', N'Card 3 text', 'lines', 1000, 1, 380, N'Thoughtful product choices that complement your treatment and beauty routine.'),
    ('home.expect.4.title', N'Home', N'What to expect', N'Card 4 title', 'text', 200, 1, 390, N'Personalized Treatments'),
    ('home.expect.4.text', N'Home', N'What to expect', N'Card 4 text', 'lines', 1000, 1, 400, N'Time to understand your preferences, your needs, and what feeling beautiful means to you.'),
    ('home.expect.5.title', N'Home', N'What to expect', N'Card 5 title', 'text', 200, 1, 410, N'Hygienic Environment'),
    ('home.expect.5.text', N'Home', N'What to expect', N'Card 5 text', 'lines', 1000, 1, 420, N'Clean spaces and considered routines are essential to our approach to comfortable care.'),
    ('home.expect.6.title', N'Home', N'What to expect', N'Card 6 title', 'text', 200, 1, 430, N'Professional Equipment'),
    ('home.expect.6.text', N'Home', N'What to expect', N'Card 6 text', 'lines', 1000, 1, 440, N'Purposeful tools and careful technique, for a beautifully finished experience.'),
    ('home.offers.title', N'Home', N'Offers and gallery', N'Offers heading', 'text', 200, 1, 450, N'Current offers'),
    ('gallery.title', N'Home', N'Offers and gallery', N'Gallery heading', 'text', 200, 1, 460, N'Inspiration gallery'),
    ('gallery.text', N'Home', N'Offers and gallery', N'Gallery text', 'text', 200, 1, 470, N'Looks and finishes to bring to your consultation.'),
    ('gallery.note', N'Home', N'Offers and gallery', N'Note under the gallery', 'text', 300, 0, 480, N'Curated inspiration photography; not a portfolio of completed client treatments.'),
    ('home.reviews.title', N'Home', N'Reviews', N'Heading', 'text', 200, 1, 490, N'What a visit could feel like'),
    ('home.reviews.text', N'Home', N'Reviews', N'Text', 'text', 200, 1, 500, N'Sample stories showing the experience we envision.'),
    ('home.reviews.1.quote', N'Home', N'Reviews', N'Review 1 (empty hides it)', 'lines', 500, 0, 510, N'From the warm welcome to the finishing touches, every little detail felt so thoughtful. A lovely moment just for me.'),
    ('home.reviews.1.name', N'Home', N'Reviews', N'Review 1 name', 'text', 80, 0, 520, N'Ananya S.'),
    ('home.reviews.1.detail', N'Home', N'Reviews', N'Review 1 detail', 'text', 120, 0, 530, N'Self-care ritual · Demo review'),
    ('home.reviews.2.quote', N'Home', N'Reviews', N'Review 2 (empty hides it)', 'lines', 500, 0, 540, N'Exactly the soft, natural look I had imagined. I felt like the most confident version of myself on my special day.'),
    ('home.reviews.2.name', N'Home', N'Reviews', N'Review 2 name', 'text', 80, 0, 550, N'Priya M.'),
    ('home.reviews.2.detail', N'Home', N'Reviews', N'Review 2 detail', 'text', 120, 0, 560, N'Bridal beauty · Demo review'),
    ('home.reviews.3.quote', N'Home', N'Reviews', N'Review 3 (empty hides it)', 'lines', 500, 0, 570, N'A peaceful space, a fresh look, and such attentive care. The kind of appointment you look forward to all week.'),
    ('home.reviews.3.name', N'Home', N'Reviews', N'Review 3 name', 'text', 80, 0, 580, N'Rhea K.'),
    ('home.reviews.3.detail', N'Home', N'Reviews', N'Review 3 detail', 'text', 120, 0, 590, N'Hair transformation · Demo review'),
    ('home.faq.title', N'Home', N'Questions', N'Heading', 'text', 200, 1, 600, N'Before your visit'),
    ('home.faq.text', N'Home', N'Questions', N'Text', 'text', 200, 1, 610, N'Booking, choosing a treatment, and pricing.'),
    ('home.faq.1.q', N'Home', N'Questions', N'Question 1', 'text', 200, 1, 620, N'How do I book an appointment?'),
    ('home.faq.1.a', N'Home', N'Questions', N'Answer 1', 'lines', 1000, 1, 630, N'Choose your preferred service, date, and time on our appointment page. Your request is saved for the studio to review. The appointment is confirmed separately.'),
    ('home.faq.2.q', N'Home', N'Questions', N'Question 2', 'text', 200, 1, 640, N'Can I get help choosing a treatment?'),
    ('home.faq.2.a', N'Home', N'Questions', N'Answer 2', 'lines', 1000, 1, 650, N'Of course. Include your goals or preferences in the special requirements field when planning your visit. Our service pages also explain each treatment’s approach and estimated duration.'),
    ('home.faq.3.q', N'Home', N'Questions', N'Question 3', 'text', 200, 1, 660, N'What should I know about pricing?'),
    ('home.faq.3.a', N'Home', N'Questions', N'Answer 3', 'lines', 1000, 1, 670, N'The starting prices are in Indian rupees. The studio confirms the final price after discussing hair length, treatment needs, and your chosen package.'),
    ('home.cta.title', N'Home', N'Closing banner', N'Heading', 'lines', 150, 1, 680, N'Ready to Reveal Your' + NCHAR(10) + N'Natural Beauty?'),
    ('home.cta.text', N'Home', N'Closing banner', N'Text', 'text', 200, 1, 690, N'Book your beauty experience with our professional team.'),
    ('about.hero.title', N'Our story', N'Page heading', N'Heading', 'text', 200, 1, 700, N'Beauty, made personal.'),
    ('about.hero.text', N'Our story', N'Page heading', N'Text', 'text', 200, 1, 710, N'A space to slow down, feel cared for, and rediscover what makes you beautifully you.'),
    ('about.story.title', N'Our story', N'Story', N'Heading', 'lines', 150, 1, 720, N'Where elegance' + NCHAR(10) + N'meets expertise.'),
    ('about.story.text', N'Our story', N'Story', N'Paragraphs (one per line)', 'lines', 2000, 1, 730, N'Roselle began with a simple idea: beauty should feel as good as it looks. A considered space, an unhurried conversation, a treatment chosen around you.' + NCHAR(10) + N'Our studio concept brings hair, skin, makeup, and self-care together under one roof. From a fresh cut to the finishing touches on your wedding day, every detail is designed to feel personal.' + NCHAR(10) + N'We believe the best beauty experience starts with listening. Your style, your routine, and your comfort shape the journey.'),
    ('about.story.image1', N'Our story', N'Story', N'Large photo', 'image', 40, 1, 740, N'salon.jpg'),
    ('about.story.image2', N'Our story', N'Story', N'Small photo', 'image', 40, 1, 750, N'beauty.jpg'),
    ('about.values.title', N'Our story', N'Our approach', N'Heading', 'lines', 150, 1, 760, N'A little care.' + NCHAR(10) + N'A beautiful difference.'),
    ('about.values.text', N'Our story', N'Our approach', N'Text', 'lines', 400, 1, 770, N'Beauty is individual. Our approach is to enhance what is already there, with thoughtful choices and time dedicated to you.'),
    ('about.values.1.title', N'Our story', N'Our approach', N'Card 1 title', 'text', 200, 1, 780, N'Care that sees you.'),
    ('about.values.1.text', N'Our story', N'Our approach', N'Card 1 text', 'lines', 1000, 1, 790, N'Make everyday beauty feel welcoming, personal, and effortless through treatments built around individual needs.'),
    ('about.values.2.title', N'Our story', N'Our approach', N'Card 2 title', 'text', 200, 1, 800, N'Confidence, naturally.'),
    ('about.values.2.text', N'Our story', N'Our approach', N'Card 2 text', 'lines', 1000, 1, 810, N'Create a place where every guest can feel comfortable in their own skin and inspired by their own style.'),
    ('about.values.3.title', N'Our story', N'Our approach', N'Card 3 title', 'text', 200, 1, 820, N'Less rush. More ritual.'),
    ('about.values.3.text', N'Our story', N'Our approach', N'Card 3 text', 'lines', 1000, 1, 830, N'Bring intention to the small things: a careful consultation, a peaceful setting, and a finishing touch that feels right.'),
    ('about.team.title', N'Our story', N'Specialists', N'Heading', 'text', 200, 1, 840, N'Meet your beauty specialists.'),
    ('about.team.text', N'Our story', N'Specialists', N'Text', 'text', 200, 1, 850, N'Different talents. One shared love for helping you feel your best.'),
    ('about.team.note', N'Our story', N'Specialists', N'Small note', 'text', 300, 0, 860, N'Sample team profiles · illustrative stock photography'),
    ('about.team.1.name', N'Our story', N'Specialists', N'Specialist 1 name or title', 'text', 200, 1, 870, N'The style artist'),
    ('about.team.1.role', N'Our story', N'Specialists', N'Specialist 1 speciality', 'text', 200, 1, 880, N'Hair & colour'),
    ('about.team.1.text', N'Our story', N'Specialists', N'Specialist 1 text', 'lines', 400, 1, 890, N'Fresh cuts, lived-in colour, and styling that works as beautifully at home as it does in the salon.'),
    ('about.team.1.image', N'Our story', N'Specialists', N'Specialist 1 photo', 'image', 40, 1, 900, N'hair.jpg'),
    ('about.team.2.name', N'Our story', N'Specialists', N'Specialist 2 name or title', 'text', 200, 1, 910, N'The finishing touch'),
    ('about.team.2.role', N'Our story', N'Specialists', N'Specialist 2 speciality', 'text', 200, 1, 920, N'Makeup & bridal'),
    ('about.team.2.text', N'Our story', N'Specialists', N'Specialist 2 text', 'lines', 400, 1, 930, N'Soft radiance or a statement look, thoughtfully created around your features and your occasion.'),
    ('about.team.2.image', N'Our story', N'Specialists', N'Specialist 2 photo', 'image', 40, 1, 940, N'bridal.jpg'),
    ('about.team.3.name', N'Our story', N'Specialists', N'Specialist 3 name or title', 'text', 200, 1, 950, N'The glow guide'),
    ('about.team.3.role', N'Our story', N'Specialists', N'Specialist 3 speciality', 'text', 200, 1, 960, N'Skin & wellbeing'),
    ('about.team.3.text', N'Our story', N'Specialists', N'Specialist 3 text', 'lines', 400, 1, 970, N'A gentle approach to skincare, with restorative rituals and advice that fits your daily routine.'),
    ('about.team.3.image', N'Our story', N'Specialists', N'Specialist 3 photo', 'image', 40, 1, 980, N'facial.jpg'),
    ('about.visit.title', N'Our story', N'The visit', N'Heading', 'lines', 150, 1, 990, N'Your time.' + NCHAR(10) + N'Your beautiful escape.'),
    ('about.visit.text', N'Our story', N'The visit', N'Text', 'lines', 500, 1, 1000, N'A comfortable chair. A little quiet. A beauty ritual with room to breathe. From your first hello to your final mirror moment, the experience matters.'),
    ('about.visit.image', N'Our story', N'The visit', N'Photo', 'image', 40, 1, 1010, N'salon.jpg'),
    ('about.visit.1.title', N'Our story', N'The visit', N'Step 1 title', 'text', 200, 1, 1020, N'A conversation first'),
    ('about.visit.1.text', N'Our story', N'The visit', N'Step 1 text', 'lines', 1000, 1, 1030, N'Share your preferences, everyday routine, and the look you have in mind.'),
    ('about.visit.2.title', N'Our story', N'The visit', N'Step 2 title', 'text', 200, 1, 1040, N'A ritual just for you'),
    ('about.visit.2.text', N'Our story', N'The visit', N'Step 2 text', 'lines', 1000, 1, 1050, N'Choose a service and discuss the approach, timing, and price before getting started.'),
    ('about.visit.3.title', N'Our story', N'The visit', N'Step 3 title', 'text', 200, 1, 1060, N'Care that goes home'),
    ('about.visit.3.text', N'Our story', N'The visit', N'Step 3 text', 'lines', 1000, 1, 1070, N'Finish with simple aftercare guidance to help your look last beyond the appointment.'),
    ('about.trust.title', N'Our story', N'Why choose us', N'Heading', 'lines', 150, 1, 1080, N'Care you can feel.' + NCHAR(10) + N'Confidence you can carry.'),
    ('about.trust.1.title', N'Our story', N'Why choose us', N'Card 1 title', 'text', 200, 1, 1090, N'Personal attention'),
    ('about.trust.1.text', N'Our story', N'Why choose us', N'Card 1 text', 'lines', 1000, 1, 1100, N'Space to ask questions and choose what feels right for you.'),
    ('about.trust.2.title', N'Our story', N'Why choose us', N'Card 2 title', 'text', 200, 1, 1110, N'Thoughtful products'),
    ('about.trust.2.text', N'Our story', N'Why choose us', N'Card 2 text', 'lines', 1000, 1, 1120, N'Carefully considered product choices for each beauty ritual.'),
    ('about.trust.3.title', N'Our story', N'Why choose us', N'Card 3 title', 'text', 200, 1, 1130, N'Comfort & hygiene'),
    ('about.trust.3.text', N'Our story', N'Why choose us', N'Card 3 text', 'lines', 1000, 1, 1140, N'A clean, calming environment is central to the studio concept.'),
    ('about.trust.4.title', N'Our story', N'Why choose us', N'Card 4 title', 'text', 200, 1, 1150, N'Clear choices'),
    ('about.trust.4.text', N'Our story', N'Why choose us', N'Card 4 text', 'lines', 1000, 1, 1160, N'Explore estimated durations and starting prices before you visit.'),
    ('about.cta.title', N'Our story', N'Closing banner', N'Heading', 'lines', 150, 1, 1170, N'Your next chapter starts' + NCHAR(10) + N'with a little self-care.'),
    ('about.cta.text', N'Our story', N'Closing banner', N'Text', 'text', 200, 1, 1180, N'Find your favourite ritual. We’ll help you take the next step.'),
    ('services.hero.title', N'Services', N'Page heading', N'Heading', 'text', 200, 1, 1190, N'Treatments and prices'),
    ('services.hero.text', N'Services', N'Page heading', N'Text', 'text', 200, 1, 1200, N'Hair, skin, makeup, nails and body care. Every treatment lists its duration and starting price.'),
    ('services.price.title', N'Services', N'Price list', N'Heading', 'text', 200, 1, 1210, N'Price list'),
    ('services.price.text', N'Services', N'Price list', N'Text', 'lines', 400, 1, 1220, N'Know the starting price before you visit. We will talk through your preferences and agree on the final treatment plan together.'),
    ('services.price.note', N'Services', N'Price list', N'Price note', 'text', 300, 0, 1230, N'Starting prices in INR. Final price depends on your consultation, selected treatment, and hair length where applicable.'),
    ('services.faq.title', N'Services', N'Questions', N'Heading', 'text', 200, 1, 1240, N'Common questions'),
    ('services.faq.text', N'Services', N'Questions', N'Text', 'text', 200, 1, 1250, N'Not sure where to begin? A conversation is always a lovely place to start.'),
    ('services.faq.1.q', N'Services', N'Questions', N'Question 1', 'text', 200, 1, 1260, N'How do I choose the right treatment?'),
    ('services.faq.1.a', N'Services', N'Questions', N'Answer 1', 'lines', 1000, 1, 1270, N'Start with the service that feels closest to what you are looking for, or choose a consultation on the appointment form. Share your preferences and any sensitivities so your treatment can be discussed before you begin.'),
    ('services.faq.2.q', N'Services', N'Questions', N'Question 2', 'text', 200, 1, 1280, N'Can I combine a few treatments?'),
    ('services.faq.2.a', N'Services', N'Questions', N'Answer 2', 'lines', 1000, 1, 1290, N'Yes, you can request more than one treatment in the special requirements field. The studio would confirm the order, total duration, price, and availability before accepting a live booking.'),
    ('services.faq.3.q', N'Services', N'Questions', N'Question 3', 'text', 200, 1, 1300, N'Are these prices and bookings live?'),
    ('services.faq.3.a', N'Services', N'Questions', N'Answer 3', 'lines', 1000, 1, 1310, N'The treatment menu and starting prices are updated by the studio. An appointment request is saved for review; it does not reserve a slot until the studio confirms it.'),
    ('services.faq.4.q', N'Services', N'Questions', N'Question 4', 'text', 200, 1, 1320, N'Is a consultation needed for hair colour?'),
    ('services.faq.4.a', N'Services', N'Questions', N'Answer 4', 'lines', 1000, 1, 1330, N'A colour consultation helps establish your hair history, desired result, and treatment plan. Patch testing requirements and preparation should be confirmed before your colour appointment.'),
    ('services.cta.title', N'Services', N'Closing banner', N'Heading', 'text', 200, 1, 1340, N'Ready to choose a treatment?'),
    ('services.cta.text', N'Services', N'Closing banner', N'Text', 'text', 200, 1, 1350, N'Send your preferred date and time. The studio confirms availability.'),
    ('products.hero.title', N'Products', N'Page heading', N'Heading', 'text', 200, 1, 1360, N'Products for home'),
    ('products.hero.text', N'Products', N'Page heading', N'Text', 'text', 200, 1, 1370, N'Skincare, hair care and makeup to use between visits.'),
    ('products.note', N'Products', N'Page heading', N'Note under the products', 'lines', 500, 0, 1380, N'Sample collection. Product names, sizes, descriptions, and prices are illustrative; photographs show representative products. Your bag is saved in this browser. No orders or payments are processed.'),
    ('products.help.title', N'Products', N'Help choosing', N'Heading', 'text', 200, 1, 1390, N'Not sure what suits you?'),
    ('products.help.intro', N'Products', N'Help choosing', N'Lead text', 'text', 200, 1, 1400, N'An unhurried morning. A favourite shade. A few minutes, just for you.'),
    ('products.help.text', N'Products', N'Help choosing', N'Paragraphs (one per line)', 'lines', 1500, 1, 1410, N'Your routine doesn''t need to be complicated to feel special. Explore a few considered essentials and make room for the rituals you enjoy.' + NCHAR(10) + N'Unsure what might suit your skin or hair? Start with a conversation during your next studio consultation.'),
    ('products.help.image1', N'Products', N'Help choosing', N'Large photo', 'image', 40, 1, 1420, N'products.jpg'),
    ('products.help.image2', N'Products', N'Help choosing', N'Small photo', 'image', 40, 1, 1430, N'product-serum.jpg'),
    ('products.info.1.title', N'Products', N'Information cards', N'Card 1 title', 'text', 200, 1, 1440, N'Your personal edit'),
    ('products.info.1.text', N'Products', N'Information cards', N'Card 1 text', 'lines', 1000, 1, 1450, N'Try adding a few favourites to your bag. You can change quantities or remove them whenever you like.'),
    ('products.info.2.title', N'Products', N'Information cards', N'Card 2 title', 'text', 200, 1, 1460, N'A considered routine'),
    ('products.info.2.text', N'Products', N'Information cards', N'Card 2 text', 'lines', 1000, 1, 1470, N'Discover the category that fits your ritual, from everyday skincare to little finishing touches.'),
    ('products.info.3.title', N'Products', N'Information cards', N'Card 3 title', 'text', 200, 1, 1480, N'A little guidance'),
    ('products.info.3.text', N'Products', N'Information cards', N'Card 3 text', 'lines', 1000, 1, 1490, N'Use the appointment form to request a consultation and share what you would like help choosing.'),
    ('products.cta.title', N'Products', N'Closing banner', N'Heading', 'text', 200, 1, 1500, N'Prefer it done for you?'),
    ('products.cta.text', N'Products', N'Closing banner', N'Text', 'text', 200, 1, 1510, N'A little expert care can be the start of a lovely new ritual.'),
    ('contact.hero.title', N'Contact', N'Page heading', N'Heading', 'text', 200, 1, 1520, N'Book an appointment'),
    ('contact.hero.text', N'Contact', N'Page heading', N'Text', 'text', 200, 1, 1530, N'Send your preferred treatment, date and time. The studio confirms availability separately.'),
    ('contact.find.title', N'Contact', N'Location', N'Heading', 'text', 200, 1, 1540, N'Find the studio'),
    ('contact.find.text', N'Contact', N'Location', N'Text', 'lines', 400, 1, 1550, N'Designed as a little escape from the everyday, with a warm welcome waiting inside.'),
    ('contact.find.area', N'Contact', N'Location', N'Area shown on the map panel', 'text', 200, 1, 1560, N'Indiranagar, Bengaluru'),
    ('contact.faq.title', N'Contact', N'Questions', N'Heading', 'text', 200, 1, 1570, N'Booking questions'),
    ('contact.faq.text', N'Contact', N'Questions', N'Text', 'text', 200, 1, 1580, N'Answers to help you plan a comfortable, unhurried visit.'),
    ('contact.faq.1.q', N'Contact', N'Questions', N'Question 1', 'text', 200, 1, 1590, N'Does this form confirm my appointment?'),
    ('contact.faq.1.a', N'Contact', N'Questions', N'Answer 1', 'lines', 1000, 1, 1600, N'The form saves your request and gives you a reference. The studio will confirm availability separately.'),
    ('contact.faq.2.q', N'Contact', N'Questions', N'Question 2', 'text', 200, 1, 1610, N'How do I choose the right treatment?'),
    ('contact.faq.2.a', N'Contact', N'Questions', N'Answer 2', 'lines', 1000, 1, 1620, N'Start with our service menu for descriptions, durations, and current starting prices. If you are unsure, choose “A personal consultation / package” in the form and tell us what you have in mind.'),
    ('contact.faq.3.q', N'Contact', N'Questions', N'Question 3', 'text', 200, 1, 1630, N'Can I combine treatments or plan a bridal look?'),
    ('contact.faq.3.a', N'Contact', N'Questions', N'Answer 3', 'lines', 1000, 1, 1640, N'Yes, you can describe a combination of treatments or your bridal plans in the special requirements field. A live salon would discuss your preferences, treatment timings, and the final quote before confirming.'),
    ('contact.faq.4.q', N'Contact', N'Questions', N'Question 4', 'text', 200, 1, 1650, N'Can I change my preferred date or time?'),
    ('contact.faq.4.a', N'Contact', N'Questions', N'Answer 4', 'lines', 1000, 1, 1660, N'Before submitting, you can change your preferred date or time. After submitting, contact the studio with your reference to request a change.')
) AS s (ContentKey, Page, Section, Label, Kind, MaxLength, IsRequired, SortOrder, Value)
WHERE NOT EXISTS (SELECT 1 FROM dbo.SiteContent c WHERE c.ContentKey = s.ContentKey);
GO
-- Offers may now use uploaded photos. The API checks that the image exists.
IF OBJECT_ID(N'dbo.CK_BeautyOffers_Image', N'C') IS NOT NULL
    ALTER TABLE dbo.BeautyOffers DROP CONSTRAINT CK_BeautyOffers_Image;
GO
