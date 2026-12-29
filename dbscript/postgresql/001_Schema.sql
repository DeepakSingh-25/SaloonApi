CREATE SCHEMA "dbo";

CREATE TABLE "dbo"."AdminRecoveryCodes" (
  "AdminId" uuid NOT NULL,
  "CodeHash" bytea NOT NULL
);

CREATE TABLE "dbo"."AdminUsers" (
  "Id" uuid NOT NULL,
  "Name" varchar(100) NOT NULL,
  "Email" varchar(254) NOT NULL,
  "PasswordHash" bytea NOT NULL,
  "PasswordSalt" bytea NOT NULL,
  "PasswordIterations" integer NOT NULL,
  "CreatedAtUtc" timestamp(3) without time zone NOT NULL,
  "TotpSecretProtected" bytea,
  "TotpPendingProtected" bytea,
  "TotpPendingExpiresUtc" timestamp(3) without time zone,
  "TotpLastUsedStep" bigint
);

CREATE TABLE "dbo"."BeautyOffers" (
  "Id" varchar(80) NOT NULL,
  "Title" varchar(120) NOT NULL,
  "Eyebrow" varchar(80) NOT NULL,
  "Description" varchar(500) NOT NULL,
  "ImageKey" varchar(40) NOT NULL,
  "StartsOn" date,
  "EndsOn" date,
  "IsActive" boolean DEFAULT true NOT NULL,
  "SortOrder" integer DEFAULT 0 NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);

CREATE TABLE "dbo"."BeautyProducts" (
  "Id" varchar(80) NOT NULL,
  "Name" varchar(120) NOT NULL,
  "Category" varchar(40) NOT NULL,
  "Size" varchar(40) NOT NULL,
  "Price" numeric(10,2) NOT NULL,
  "Description" varchar(500) NOT NULL,
  "ImageKey" varchar(40) NOT NULL,
  "IsAvailable" boolean DEFAULT true NOT NULL,
  "SortOrder" integer DEFAULT 0 NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);

CREATE TABLE "dbo"."BeautyServices" (
  "Id" varchar(80) NOT NULL,
  "Name" varchar(120) NOT NULL,
  "Price" numeric(10,2) NOT NULL,
  "DurationMinutes" smallint NOT NULL,
  "IsAvailable" boolean DEFAULT true NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL,
  "GroupName" varchar(40) DEFAULT '' NOT NULL,
  "Category" varchar(80) DEFAULT '' NOT NULL,
  "ImageKey" varchar(40) DEFAULT 'beauty.jpg' NOT NULL,
  "ImageAlt" varchar(200) DEFAULT '' NOT NULL,
  "Description" varchar(500) DEFAULT '' NOT NULL,
  "Detail" varchar(2000) DEFAULT '' NOT NULL,
  "Benefits" varchar(2000) DEFAULT '' NOT NULL,
  "Steps" varchar(2000) DEFAULT '' NOT NULL,
  "IsFeatured" boolean DEFAULT false NOT NULL,
  "SortOrder" integer DEFAULT 0 NOT NULL
);

CREATE TABLE "dbo"."ContactRequests" (
  "Id" uuid NOT NULL,
  "Reference" varchar(32) NOT NULL,
  "CustomerName" varchar(100) NOT NULL,
  "Mobile" varchar(10) NOT NULL,
  "Email" varchar(254) NOT NULL,
  "Service" varchar(80) NOT NULL,
  "PreferredDate" date NOT NULL,
  "PreferredTime" time(0) without time zone NOT NULL,
  "Requirements" varchar(1000),
  "Status" varchar(20) DEFAULT 'Pending' NOT NULL,
  "CreatedAtUtc" timestamp(3) without time zone NOT NULL,
  "InternalNotes" varchar(1000),
  "ConfirmedDate" date,
  "ConfirmedTime" time(0) without time zone,
  "UpdatedAtUtc" timestamp(3) without time zone
);

CREATE TABLE "dbo"."GalleryPhotos" (
  "Id" varchar(80) NOT NULL,
  "Title" varchar(120) NOT NULL,
  "Category" varchar(40) NOT NULL,
  "ImageAlt" varchar(200) NOT NULL,
  "ImageKey" varchar(40) NOT NULL,
  "IsTall" boolean DEFAULT false NOT NULL,
  "IsVisible" boolean DEFAULT true NOT NULL,
  "SortOrder" integer DEFAULT 0 NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);

CREATE TABLE "dbo"."NewsletterSubscribers" (
  "Email" varchar(254) NOT NULL,
  "CreatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);

CREATE TABLE "dbo"."ProductOrderItems" (
  "OrderId" uuid NOT NULL,
  "ProductId" varchar(80) NOT NULL,
  "ProductName" varchar(120) NOT NULL,
  "Size" varchar(40) NOT NULL,
  "UnitPrice" numeric(10,2) NOT NULL,
  "Quantity" integer NOT NULL
);

CREATE TABLE "dbo"."ProductOrders" (
  "Id" uuid NOT NULL,
  "Reference" varchar(32) NOT NULL,
  "CustomerName" varchar(100) NOT NULL,
  "Mobile" varchar(10) NOT NULL,
  "Email" varchar(254) NOT NULL,
  "Notes" varchar(1000),
  "Total" numeric(14,2) NOT NULL,
  "Status" varchar(20) DEFAULT 'Pending' NOT NULL,
  "InternalNotes" varchar(1000),
  "CreatedAtUtc" timestamp(3) without time zone NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone
);

CREATE TABLE "dbo"."SiteContent" (
  "ContentKey" varchar(60) NOT NULL,
  "Page" varchar(40) NOT NULL,
  "Section" varchar(80) NOT NULL,
  "Label" varchar(80) NOT NULL,
  "Kind" varchar(10) NOT NULL,
  "MaxLength" integer NOT NULL,
  "IsRequired" boolean NOT NULL,
  "SortOrder" integer NOT NULL,
  "Value" varchar(2000) NOT NULL,
  "UpdatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);

CREATE TABLE "dbo"."SiteImages" (
  "Name" varchar(40) NOT NULL,
  "ContentType" varchar(20) NOT NULL,
  "Data" bytea NOT NULL,
  "CreatedAtUtc" timestamp(3) without time zone DEFAULT (clock_timestamp() AT TIME ZONE 'UTC') NOT NULL
);
