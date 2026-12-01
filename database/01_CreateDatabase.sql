/*
  RentHome — начальная схема базы данных.
  Выполнить в SQL Server Management Studio (SSMS).
  Скрипт создаёт базу и основные таблицы для дальнейшей разработки.
*/

IF DB_ID(N'RentHomeDb') IS NULL
    CREATE DATABASE RentHomeDb;
GO

USE RentHomeDb;
GO

CREATE TABLE dbo.Users
(
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    FullName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(256) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(500) NOT NULL,
    Phone NVARCHAR(30) NULL,
    AvatarPath NVARCHAR(500) NULL,
    Role NVARCHAR(30) NOT NULL
        CONSTRAINT CK_Users_Role CHECK (Role IN (N'Tenant', N'Landlord', N'Admin')),
    IsBlocked BIT NOT NULL CONSTRAINT DF_Users_IsBlocked DEFAULT (0),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME())
);
GO

CREATE TABLE dbo.Cities
(
    CityId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Amenities
(
    AmenityId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(100) NOT NULL UNIQUE
);
GO

CREATE TABLE dbo.Properties
(
    PropertyId INT IDENTITY(1,1) PRIMARY KEY,
    OwnerId INT NOT NULL,
    CityId INT NOT NULL,
    Title NVARCHAR(180) NOT NULL,
    Description NVARCHAR(MAX) NULL,
    Address NVARCHAR(300) NOT NULL,
    PricePerNight DECIMAL(12,2) NOT NULL CHECK (PricePerNight > 0),
    Rooms TINYINT NOT NULL CHECK (Rooms > 0),
    Guests TINYINT NOT NULL CHECK (Guests > 0),
    MainPhotoPath NVARCHAR(500) NULL,
    ModerationStatus NVARCHAR(30) NOT NULL DEFAULT N'Pending'
        CHECK (ModerationStatus IN (N'Pending', N'Approved', N'Rejected', N'Blocked')),
    CreatedAt DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Properties_Users FOREIGN KEY (OwnerId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Properties_Cities FOREIGN KEY (CityId) REFERENCES dbo.Cities(CityId)
);
GO

CREATE TABLE dbo.PropertyAmenities
(
    PropertyId INT NOT NULL,
    AmenityId INT NOT NULL,
    CONSTRAINT PK_PropertyAmenities PRIMARY KEY (PropertyId, AmenityId),
    CONSTRAINT FK_PropertyAmenities_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties(PropertyId) ON DELETE CASCADE,
    CONSTRAINT FK_PropertyAmenities_Amenities FOREIGN KEY (AmenityId) REFERENCES dbo.Amenities(AmenityId)
);
GO

CREATE TABLE dbo.Bookings
(
    BookingId INT IDENTITY(1,1) PRIMARY KEY,
    PropertyId INT NOT NULL,
    TenantId INT NOT NULL,
    CheckIn DATE NOT NULL,
    CheckOut DATE NOT NULL,
    Nights AS DATEDIFF(DAY, CheckIn, CheckOut) PERSISTED,
    PricePerNight DECIMAL(12,2) NOT NULL,
    ServiceFee DECIMAL(12,2) NOT NULL DEFAULT (0),
    TotalPrice DECIMAL(12,2) NOT NULL,
    Status NVARCHAR(30) NOT NULL DEFAULT N'Pending'
        CHECK (Status IN (N'Pending', N'Confirmed', N'Paid', N'Completed', N'Cancelled', N'Rejected')),
    CreatedAt DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT CK_Bookings_Dates CHECK (CheckOut > CheckIn),
    CONSTRAINT FK_Bookings_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties(PropertyId),
    CONSTRAINT FK_Bookings_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Users(UserId)
);
GO

CREATE TABLE dbo.Favorites
(
    TenantId INT NOT NULL,
    PropertyId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Favorites PRIMARY KEY (TenantId, PropertyId),
    CONSTRAINT FK_Favorites_Users FOREIGN KEY (TenantId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE,
    CONSTRAINT FK_Favorites_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties(PropertyId) ON DELETE CASCADE
);
GO

CREATE TABLE dbo.Reviews
(
    ReviewId INT IDENTITY(1,1) PRIMARY KEY,
    BookingId INT NOT NULL UNIQUE,
    PropertyId INT NOT NULL,
    TenantId INT NOT NULL,
    Rating TINYINT NOT NULL CHECK (Rating BETWEEN 1 AND 5),
    ReviewText NVARCHAR(2000) NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Reviews_Bookings FOREIGN KEY (BookingId) REFERENCES dbo.Bookings(BookingId),
    CONSTRAINT FK_Reviews_Properties FOREIGN KEY (PropertyId) REFERENCES dbo.Properties(PropertyId),
    CONSTRAINT FK_Reviews_Tenants FOREIGN KEY (TenantId) REFERENCES dbo.Users(UserId)
);
GO

/* Стартовые справочники */
INSERT INTO dbo.Cities (Name)
VALUES (N'Минск'), (N'Брест'), (N'Гродно'), (N'Витебск'), (N'Гомель'), (N'Могилёв');
GO

INSERT INTO dbo.Amenities (Name)
VALUES (N'Wi-Fi'), (N'Парковка'), (N'Кондиционер'), (N'Кухня'), (N'Стиральная машина'), (N'Балкон');
GO


/* Индексы для частых запросов каталога и истории бронирований */
CREATE INDEX IX_Properties_Catalog
    ON dbo.Properties (ModerationStatus, CityId, PricePerNight, CreatedAt DESC);
GO

CREATE INDEX IX_Bookings_PropertyDates
    ON dbo.Bookings (PropertyId, CheckIn, CheckOut, Status);
GO

CREATE INDEX IX_Bookings_TenantHistory
    ON dbo.Bookings (TenantId, CreatedAt DESC);
GO
