/* RentHome — этап 11: ответы владельцев на отзывы */
IF COL_LENGTH('dbo.Reviews','OwnerReply') IS NULL
    ALTER TABLE dbo.Reviews ADD OwnerReply NVARCHAR(2000) NULL;
GO
IF COL_LENGTH('dbo.Reviews','OwnerReplyAt') IS NULL
    ALTER TABLE dbo.Reviews ADD OwnerReplyAt DATETIME2 NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id=OBJECT_ID('dbo.Reviews') AND name='IX_Reviews_Property_CreatedAt')
    CREATE INDEX IX_Reviews_Property_CreatedAt ON dbo.Reviews(PropertyId,CreatedAt DESC) INCLUDE(Rating,TenantId,OwnerReply);
GO
