-- Product orders placed from the website shopping bag. No online payment is taken.
-- This file is UTF-8. Run after 008: sqlcmd -S <server> -d Saloon -E -C -b -I -f 65001 -i dbscript/009_ProductOrders.sql
-- Safe to run more than once: never overwrites owner edits.
SET XACT_ABORT ON;
SET NOCOUNT ON;
GO
IF OBJECT_ID(N'dbo.ProductOrders', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProductOrders (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_ProductOrders PRIMARY KEY,
        Reference varchar(32) NOT NULL CONSTRAINT UQ_ProductOrders_Reference UNIQUE,
        CustomerName nvarchar(100) NOT NULL,
        Mobile varchar(10) NOT NULL,
        Email nvarchar(254) NOT NULL,
        Notes nvarchar(1000) NULL,
        Total decimal(14,2) NOT NULL,
        Status varchar(20) NOT NULL CONSTRAINT DF_ProductOrders_Status DEFAULT ('Pending')
            CONSTRAINT CK_ProductOrders_Status CHECK (Status IN ('Pending', 'Confirmed', 'Completed', 'Cancelled')),
        InternalNotes nvarchar(1000) NULL,
        CreatedAtUtc datetime2(3) NOT NULL,
        UpdatedAtUtc datetime2(3) NULL
    );
    CREATE INDEX IX_ProductOrders_CreatedAtUtc ON dbo.ProductOrders (CreatedAtUtc DESC, Id DESC);
END;
GO
-- Name, size and price are copied, so an old order stays correct after a product is edited or deleted.
IF OBJECT_ID(N'dbo.ProductOrderItems', N'U') IS NULL
    CREATE TABLE dbo.ProductOrderItems (
        OrderId uniqueidentifier NOT NULL
            CONSTRAINT FK_ProductOrderItems_ProductOrders REFERENCES dbo.ProductOrders (Id) ON DELETE CASCADE,
        ProductId varchar(80) NOT NULL,
        ProductName nvarchar(120) NOT NULL,
        Size nvarchar(40) NOT NULL,
        UnitPrice decimal(10,2) NOT NULL,
        Quantity int NOT NULL CONSTRAINT CK_ProductOrderItems_Quantity CHECK (Quantity BETWEEN 1 AND 99),
        CONSTRAINT PK_ProductOrderItems PRIMARY KEY (OrderId, ProductId)
    );
GO
-- The original note said that no orders are processed. Replaced only if the owner has not changed it.
UPDATE dbo.SiteContent
SET Value = N'Sample collection. Product names, sizes, descriptions, and prices are illustrative; photographs show representative products. No online payment is taken. The studio confirms every order with you.',
    UpdatedAtUtc = SYSUTCDATETIME()
WHERE ContentKey = 'products.note'
  AND Value = N'Sample collection. Product names, sizes, descriptions, and prices are illustrative; photographs show representative products. Your bag is saved in this browser. No orders or payments are processed.';
GO
