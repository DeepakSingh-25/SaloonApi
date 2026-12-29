IF COL_LENGTH('dbo.ContactRequests', 'InternalNotes') IS NULL
    ALTER TABLE dbo.ContactRequests ADD InternalNotes nvarchar(1000) NULL;
IF COL_LENGTH('dbo.ContactRequests', 'ConfirmedDate') IS NULL
    ALTER TABLE dbo.ContactRequests ADD ConfirmedDate date NULL;
IF COL_LENGTH('dbo.ContactRequests', 'ConfirmedTime') IS NULL
    ALTER TABLE dbo.ContactRequests ADD ConfirmedTime time(0) NULL;
IF COL_LENGTH('dbo.ContactRequests', 'UpdatedAtUtc') IS NULL
    ALTER TABLE dbo.ContactRequests ADD UpdatedAtUtc datetime2(3) NULL;
