IF OBJECT_ID(N'dbo.AdminUsers', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdminUsers (
        Id uniqueidentifier NOT NULL CONSTRAINT PK_AdminUsers PRIMARY KEY,
        Name nvarchar(100) NOT NULL,
        Email nvarchar(254) NOT NULL,
        PasswordHash varbinary(32) NOT NULL,
        PasswordSalt varbinary(16) NOT NULL,
        PasswordIterations int NOT NULL,
        CreatedAtUtc datetime2(3) NOT NULL,
        CONSTRAINT UQ_AdminUsers_Email UNIQUE (Email)
    );
END;
