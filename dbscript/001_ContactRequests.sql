IF OBJECT_ID(N'dbo.ContactRequests', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ContactRequests (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_ContactRequests PRIMARY KEY,
        Reference varchar(32) NOT NULL,
        CustomerName nvarchar(100) NOT NULL,
        Mobile varchar(10) NOT NULL,
        Email nvarchar(254) NOT NULL,
        Service varchar(80) NOT NULL,
        PreferredDate date NOT NULL,
        PreferredTime time(0) NOT NULL,
        Requirements nvarchar(1000) NULL,
        Status varchar(20) NOT NULL CONSTRAINT DF_ContactRequests_Status DEFAULT ('Pending'),
        CreatedAtUtc datetime2(3) NOT NULL,
        CONSTRAINT UQ_ContactRequests_Reference UNIQUE (Reference)
    );
END;
