ALTER TABLE "dbo"."AdminRecoveryCodes" ADD CONSTRAINT "PK_AdminRecoveryCodes" PRIMARY KEY ("AdminId","CodeHash");

ALTER TABLE "dbo"."AdminUsers" ADD CONSTRAINT "PK_AdminUsers" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."AdminUsers" ADD CONSTRAINT "UQ_AdminUsers_Email" UNIQUE ("Email");

ALTER TABLE "dbo"."BeautyOffers" ADD CONSTRAINT "PK_BeautyOffers" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."BeautyProducts" ADD CONSTRAINT "PK_BeautyProducts" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."BeautyServices" ADD CONSTRAINT "PK_BeautyServices" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."ContactRequests" ADD CONSTRAINT "PK_ContactRequests" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."ContactRequests" ADD CONSTRAINT "UQ_ContactRequests_Reference" UNIQUE ("Reference");

ALTER TABLE "dbo"."GalleryPhotos" ADD CONSTRAINT "PK_GalleryPhotos" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."NewsletterSubscribers" ADD CONSTRAINT "PK_NewsletterSubscribers" PRIMARY KEY ("Email");

ALTER TABLE "dbo"."ProductOrderItems" ADD CONSTRAINT "PK_ProductOrderItems" PRIMARY KEY ("OrderId","ProductId");

CREATE INDEX "IX_ProductOrders_CreatedAtUtc" ON "dbo"."ProductOrders" ("CreatedAtUtc" DESC,"Id" DESC);

ALTER TABLE "dbo"."ProductOrders" ADD CONSTRAINT "PK_ProductOrders" PRIMARY KEY ("Id");

ALTER TABLE "dbo"."ProductOrders" ADD CONSTRAINT "UQ_ProductOrders_Reference" UNIQUE ("Reference");

ALTER TABLE "dbo"."SiteContent" ADD CONSTRAINT "PK_SiteContent" PRIMARY KEY ("ContentKey");

ALTER TABLE "dbo"."SiteImages" ADD CONSTRAINT "PK_SiteImages" PRIMARY KEY ("Name");

ALTER TABLE "dbo"."BeautyOffers" ADD CONSTRAINT "CK_BeautyOffers_Dates" CHECK ("StartsOn" IS NULL OR "EndsOn" IS NULL OR "StartsOn"<="EndsOn");

ALTER TABLE "dbo"."BeautyProducts" ADD CONSTRAINT "CK_BeautyProducts_Price" CHECK ("Price">=(0) AND "Price"<=(1000000));

ALTER TABLE "dbo"."BeautyServices" ADD CONSTRAINT "CK_BeautyServices_Duration" CHECK ("DurationMinutes">=(5) AND "DurationMinutes"<=(600));

ALTER TABLE "dbo"."BeautyServices" ADD CONSTRAINT "CK_BeautyServices_Price" CHECK ("Price">=(0) AND "Price"<=(1000000));

ALTER TABLE "dbo"."ProductOrderItems" ADD CONSTRAINT "CK_ProductOrderItems_Quantity" CHECK ("Quantity">=(1) AND "Quantity"<=(99));

ALTER TABLE "dbo"."ProductOrders" ADD CONSTRAINT "CK_ProductOrders_Status" CHECK ("Status"='Cancelled' OR "Status"='Completed' OR "Status"='Confirmed' OR "Status"='Pending');

ALTER TABLE "dbo"."SiteContent" ADD CONSTRAINT "CK_SiteContent_Kind" CHECK ("Kind"='day' OR "Kind"='time' OR "Kind"='phone' OR "Kind"='email' OR "Kind"='url' OR "Kind"='image' OR "Kind"='lines' OR "Kind"='text');

ALTER TABLE "dbo"."AdminRecoveryCodes" ADD CONSTRAINT "FK_AdminRecoveryCodes_AdminUsers" FOREIGN KEY ("AdminId") REFERENCES "dbo"."AdminUsers" ("Id") ON DELETE CASCADE ON UPDATE NO ACTION;

ALTER TABLE "dbo"."ProductOrderItems" ADD CONSTRAINT "FK_ProductOrderItems_ProductOrders" FOREIGN KEY ("OrderId") REFERENCES "dbo"."ProductOrders" ("Id") ON DELETE CASCADE ON UPDATE NO ACTION;
