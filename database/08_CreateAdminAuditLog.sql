/* RentHome — Stage 16: журнал административных действий */
IF OBJECT_ID(N'dbo.AdminAuditLog', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AdminAuditLog
    (
        AuditId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AdminAuditLog PRIMARY KEY,
        AdminUserId INT NULL,
        ActionType NVARCHAR(80) NOT NULL,
        Details NVARCHAR(1000) NOT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_AdminAuditLog_CreatedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_AdminAuditLog_Users FOREIGN KEY (AdminUserId) REFERENCES dbo.Users(UserId) ON DELETE SET NULL
    );
    CREATE INDEX IX_AdminAuditLog_CreatedAt ON dbo.AdminAuditLog(CreatedAt DESC, AuditId DESC);
    CREATE INDEX IX_AdminAuditLog_AdminUserId ON dbo.AdminAuditLog(AdminUserId);
END;
GO
