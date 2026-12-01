/* RentHome — этап 14: календарь доступности объектов.
   Даты хранятся как полуоткрытый интервал [StartDate, EndDate):
   EndDate — первый день, который снова доступен.
*/
IF OBJECT_ID(N'dbo.PropertyAvailabilityBlocks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PropertyAvailabilityBlocks
    (
        BlockId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PropertyAvailabilityBlocks PRIMARY KEY,
        PropertyId INT NOT NULL,
        StartDate DATE NOT NULL,
        EndDate DATE NOT NULL,
        Reason NVARCHAR(250) NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PropertyAvailabilityBlocks_CreatedAt DEFAULT(SYSDATETIME()),
        CONSTRAINT FK_PropertyAvailabilityBlocks_Properties FOREIGN KEY(PropertyId)
            REFERENCES dbo.Properties(PropertyId) ON DELETE CASCADE,
        CONSTRAINT CK_PropertyAvailabilityBlocks_Dates CHECK(EndDate > StartDate)
    );
    CREATE INDEX IX_PropertyAvailabilityBlocks_Property_Dates
        ON dbo.PropertyAvailabilityBlocks(PropertyId, StartDate, EndDate);
END;
GO
