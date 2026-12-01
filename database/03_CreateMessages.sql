USE RentHomeDb;
GO

IF OBJECT_ID(N'dbo.Messages', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Messages
    (
        MessageId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Messages PRIMARY KEY,
        PropertyId INT NOT NULL,
        TenantId INT NOT NULL,
        LandlordId INT NOT NULL,
        SenderId INT NOT NULL,
        MessageText NVARCHAR(2000) NOT NULL,
        CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Messages_CreatedAt DEFAULT (SYSUTCDATETIME()),
        IsRead BIT NOT NULL CONSTRAINT DF_Messages_IsRead DEFAULT (0),
        CONSTRAINT FK_Messages_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties(PropertyId),
        CONSTRAINT FK_Messages_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Users(UserId),
        CONSTRAINT FK_Messages_Landlords FOREIGN KEY (LandlordId) REFERENCES dbo.Users(UserId),
        CONSTRAINT FK_Messages_Senders FOREIGN KEY (SenderId) REFERENCES dbo.Users(UserId),
        CONSTRAINT CK_Messages_DifferentParticipants CHECK (TenantId <> LandlordId),
        CONSTRAINT CK_Messages_SenderIsParticipant CHECK (SenderId = TenantId OR SenderId = LandlordId),
        CONSTRAINT CK_Messages_TextNotEmpty CHECK (LEN(LTRIM(RTRIM(MessageText))) > 0)
    );

    CREATE INDEX IX_Messages_Thread
        ON dbo.Messages(PropertyId, TenantId, LandlordId, MessageId DESC);
    CREATE INDEX IX_Messages_Unread
        ON dbo.Messages(PropertyId, TenantId, LandlordId, IsRead, SenderId);
END;
GO
