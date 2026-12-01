/* RentHome — Stage 13: multiple property photos */
USE RentHomeDb;
GO

IF OBJECT_ID(N'dbo.PropertyPhotos', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.PropertyPhotos
    (
        PhotoId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PropertyPhotos PRIMARY KEY,
        PropertyId INT NOT NULL,
        PhotoPath NVARCHAR(1000) NOT NULL,
        SortOrder INT NOT NULL CONSTRAINT DF_PropertyPhotos_SortOrder DEFAULT(0),
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_PropertyPhotos_CreatedAt DEFAULT(SYSDATETIME()),
        CONSTRAINT FK_PropertyPhotos_Properties FOREIGN KEY(PropertyId)
            REFERENCES dbo.Properties(PropertyId) ON DELETE CASCADE,
        CONSTRAINT CK_PropertyPhotos_SortOrder CHECK(SortOrder >= 0)
    );
    CREATE INDEX IX_PropertyPhotos_Property_Sort
        ON dbo.PropertyPhotos(PropertyId, SortOrder, PhotoId);
END;
GO

/* Move existing cover photos into the gallery without duplicating rows. */
INSERT dbo.PropertyPhotos(PropertyId, PhotoPath, SortOrder)
SELECT p.PropertyId, p.MainPhotoPath, 0
FROM dbo.Properties p
WHERE NULLIF(LTRIM(RTRIM(p.MainPhotoPath)), N'') IS NOT NULL
  AND NOT EXISTS
  (
      SELECT 1 FROM dbo.PropertyPhotos ph
      WHERE ph.PropertyId = p.PropertyId AND ph.PhotoPath = p.MainPhotoPath
  );
GO
