/* RentHome: включение входа для трёх демонстрационных арендодателей.
   Пароль для всех трёх аккаунтов: RentHome2026!
   Скрипт меняет только PasswordHash и IsBlocked этих трёх пользователей.
*/
USE RentHomeDb;
GO
SET XACT_ABORT ON;

IF (SELECT COUNT(*) FROM dbo.Users
    WHERE Email IN (
        N'demo.owner1@renthome.local',
        N'demo.owner2@renthome.local',
        N'demo.owner3@renthome.local'
    ) AND Role = N'Landlord') <> 3
BEGIN
    THROW 51010, N'Не найдены все три демонстрационных арендодателя. Сначала выполните database/09_DemoListings.sql.', 1;
END;
GO

BEGIN TRANSACTION;
UPDATE dbo.Users
SET PasswordHash = CASE Email
    WHEN N'demo.owner1@renthome.local' THEN N'PBKDF2$210000$70Y2bLMKZO3uAPC+KcB1hg==$Eb721zLuaTccAt7k9JPGPoXBnSUS/WSVV2SjssDu4Ng='
    WHEN N'demo.owner2@renthome.local' THEN N'PBKDF2$210000$00l4sci2I7muG9EjWMomtw==$wRGq4XqoaghxK+oSUgBYIvAVn1o+qnG4hpdXSN1K7YE='
    WHEN N'demo.owner3@renthome.local' THEN N'PBKDF2$210000$FIUegNPlrnnSToxe04KxKQ==$VuQa8cP3YUpYd+jT/hpsZEMRvJkBT4lsh//8KKg6C8Y='
END,
IsBlocked = 0
WHERE Email IN (
    N'demo.owner1@renthome.local',
    N'demo.owner2@renthome.local',
    N'demo.owner3@renthome.local'
) AND Role = N'Landlord';
COMMIT TRANSACTION;

SELECT FullName, Email, Role,
       CASE WHEN IsBlocked = 0 THEN N'Активен' ELSE N'Заблокирован' END AS AccountStatus
FROM dbo.Users
WHERE Email IN (
    N'demo.owner1@renthome.local',
    N'demo.owner2@renthome.local',
    N'demo.owner3@renthome.local'
)
ORDER BY Email;
GO
