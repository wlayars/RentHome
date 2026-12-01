/*
  Назначение роли администратора существующему аккаунту.
  1. Сначала зарегистрируйте обычный аккаунт через приложение.
  2. Укажите его Email ниже и выполните скрипт в SSMS.
  Не создавайте публичную регистрацию администратора: это небезопасно.
*/
USE RentHomeDb;
GO

DECLARE @AdminEmail NVARCHAR(256) = N'alaarnest@yandex.ru';

UPDATE dbo.Users
SET Role = N'Admin'
WHERE Email = @AdminEmail;

IF @@ROWCOUNT = 0
    PRINT N'Пользователь не найден. Сначала зарегистрируйте аккаунт и проверьте Email.';
ELSE
    PRINT N'Роль администратора назначена.';
GO
