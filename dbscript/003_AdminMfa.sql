IF COL_LENGTH('dbo.AdminUsers', 'TotpSecretProtected') IS NULL
    ALTER TABLE dbo.AdminUsers ADD TotpSecretProtected varbinary(512) NULL;
IF COL_LENGTH('dbo.AdminUsers', 'TotpPendingProtected') IS NULL
    ALTER TABLE dbo.AdminUsers ADD TotpPendingProtected varbinary(512) NULL;
IF COL_LENGTH('dbo.AdminUsers', 'TotpPendingExpiresUtc') IS NULL
    ALTER TABLE dbo.AdminUsers ADD TotpPendingExpiresUtc datetime2(3) NULL;
IF COL_LENGTH('dbo.AdminUsers', 'TotpLastUsedStep') IS NULL
    ALTER TABLE dbo.AdminUsers ADD TotpLastUsedStep bigint NULL;

IF OBJECT_ID(N'dbo.AdminRecoveryCodes', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdminRecoveryCodes (
        AdminId uniqueidentifier NOT NULL,
        CodeHash varbinary(32) NOT NULL,
        CONSTRAINT PK_AdminRecoveryCodes PRIMARY KEY (AdminId, CodeHash),
        CONSTRAINT FK_AdminRecoveryCodes_AdminUsers FOREIGN KEY (AdminId) REFERENCES dbo.AdminUsers(Id) ON DELETE CASCADE
    );
END;
