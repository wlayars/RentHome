/* RentHome — этап 10: уведомления. Выполнить в базе RentHomeDb после скрипта 03_CreateMessages.sql. */
IF OBJECT_ID(N'dbo.Notifications', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Notifications
    (
        NotificationId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
        UserId INT NOT NULL,
        NotificationType NVARCHAR(30) NOT NULL,
        Title NVARCHAR(160) NOT NULL,
        Body NVARCHAR(500) NOT NULL,
        RelatedId INT NULL,
        CreatedAt DATETIME2(0) NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT SYSUTCDATETIME(),
        IsRead BIT NOT NULL CONSTRAINT DF_Notifications_IsRead DEFAULT 0,
        CONSTRAINT FK_Notifications_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId) ON DELETE CASCADE
    );
    CREATE INDEX IX_Notifications_User_Read_Date ON dbo.Notifications(UserId, IsRead, CreatedAt DESC);
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Messages_CreateNotification
ON dbo.Messages
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;
    INSERT dbo.Notifications(UserId, NotificationType, Title, Body, RelatedId)
    SELECT CASE WHEN i.SenderId = i.TenantId THEN i.LandlordId ELSE i.TenantId END,
           N'Message', N'Новое сообщение',
           LEFT(sender.FullName + N': ' + i.MessageText, 500), i.PropertyId
    FROM inserted i
    INNER JOIN dbo.Users sender ON sender.UserId = i.SenderId;
END;
GO

CREATE OR ALTER TRIGGER dbo.TR_Bookings_CreateNotifications
ON dbo.Bookings
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    /* Новая заявка — уведомление владельцу объявления. */
    INSERT dbo.Notifications(UserId, NotificationType, Title, Body, RelatedId)
    SELECT p.OwnerId, N'Booking', N'Новая заявка на бронирование',
           LEFT(N'Поступила заявка на «' + p.Title + N'» с ' + CONVERT(NVARCHAR(10), i.CheckIn, 104) + N' по ' + CONVERT(NVARCHAR(10), i.CheckOut, 104) + N'.', 500),
           i.BookingId
    FROM inserted i
    INNER JOIN dbo.Properties p ON p.PropertyId = i.PropertyId
    LEFT JOIN deleted d ON d.BookingId = i.BookingId
    WHERE d.BookingId IS NULL;

    /* Изменение статуса — уведомление арендатору и владельцу. */
    INSERT dbo.Notifications(UserId, NotificationType, Title, Body, RelatedId)
    SELECT recipients.UserId, N'BookingStatus', N'Изменение бронирования',
           LEFT(N'Статус бронирования «' + p.Title + N'» изменён на: ' + i.Status + N'.', 500), i.BookingId
    FROM inserted i
    INNER JOIN deleted d ON d.BookingId = i.BookingId AND ISNULL(d.Status,N'') <> ISNULL(i.Status,N'')
    INNER JOIN dbo.Properties p ON p.PropertyId = i.PropertyId
    CROSS APPLY (SELECT i.TenantId AS UserId UNION SELECT p.OwnerId) recipients;
END;
GO
