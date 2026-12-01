using Microsoft.Data.SqlClient;
using RentHome.Data;
using System.Data;

namespace RentHome.Repositories;

/// <summary>Административные операции RentHome. Все методы проверяют роль вызывающего пользователя.</summary>
public sealed class AdminRepository
{
    private static void EnsureAdmin(string role)
    {
        if (!string.Equals(role, "Admin", StringComparison.Ordinal))
            throw new UnauthorizedAccessException("Доступ разрешён только администратору.");
    }

    public async Task<DataTable> GetPropertiesAsync(string role)
    {
        EnsureAdmin(role);
        const string sql = @"SELECT p.PropertyId AS [ID], p.Title AS [Объявление], u.FullName AS [Владелец], u.Email AS [Email], c.Name AS [Город], p.Address AS [Адрес], p.PricePerNight AS [Цена за ночь, ₽], p.ModerationStatus AS [Статус], p.CreatedAt AS [Создано]
FROM dbo.Properties p JOIN dbo.Users u ON u.UserId=p.OwnerId JOIN dbo.Cities c ON c.CityId=p.CityId
ORDER BY CASE p.ModerationStatus WHEN N'Pending' THEN 0 ELSE 1 END, p.CreatedAt DESC;";
        return await QueryAsync(sql);
    }

    public async Task SetPropertyStatusAsync(string role, int adminId, int propertyId, string status)
    {
        EnsureAdmin(role);
        if (status is not ("Approved" or "Rejected" or "Blocked" or "Pending"))
            throw new ArgumentOutOfRangeException(nameof(status));
        const string sql = "UPDATE dbo.Properties SET ModerationStatus=@Status WHERE PropertyId=@Id;";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@Status", SqlDbType.NVarChar, 30).Value = status;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = propertyId;
        if (await cmd.ExecuteNonQueryAsync() == 0) throw new InvalidOperationException("Объявление не найдено.");
        await LogActionAsync(adminId, "PropertyStatus", $"Объявление #{propertyId}: статус изменён на {status}");
    }

    public async Task<DataTable> GetUsersAsync(string role)
    {
        EnsureAdmin(role);
        const string sql = @"SELECT UserId AS [ID], FullName AS [Имя], Email AS [Email], Phone AS [Телефон], Role AS [Роль], CASE WHEN IsBlocked=1 THEN N'Заблокирован' ELSE N'Активен' END AS [Состояние], CreatedAt AS [Дата регистрации]
FROM dbo.Users ORDER BY CreatedAt DESC;";
        return await QueryAsync(sql);
    }

    public async Task SetUserBlockedAsync(string role, int adminId, int userId, bool blocked)
    {
        EnsureAdmin(role);
        if (adminId == userId) throw new InvalidOperationException("Нельзя заблокировать собственный аккаунт.");
        const string sql = @"UPDATE dbo.Users SET IsBlocked=@Blocked WHERE UserId=@Id AND Role IN (N'Tenant',N'Landlord');";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@Blocked", SqlDbType.Bit).Value = blocked;
        cmd.Parameters.Add("@Id", SqlDbType.Int).Value = userId;
        if (await cmd.ExecuteNonQueryAsync() == 0)
            throw new InvalidOperationException("Пользователь не найден либо его роль не допускает блокировку.");
        await LogActionAsync(adminId, blocked ? "UserBlocked" : "UserUnblocked", $"Пользователь #{userId}: {(blocked ? "аккаунт заблокирован" : "аккаунт разблокирован")}");
    }

    public async Task<DataTable> GetStatisticsAsync(string role)
    {
        EnsureAdmin(role);
        const string sql = @"SELECT N'Всего пользователей' AS [Показатель], COUNT_BIG(*) AS [Значение] FROM dbo.Users
UNION ALL SELECT N'Активные объявления', COUNT_BIG(*) FROM dbo.Properties WHERE ModerationStatus=N'Approved'
UNION ALL SELECT N'Ожидают модерации', COUNT_BIG(*) FROM dbo.Properties WHERE ModerationStatus=N'Pending'
UNION ALL SELECT N'Заблокированные пользователи', COUNT_BIG(*) FROM dbo.Users WHERE IsBlocked=1
UNION ALL SELECT N'Всего бронирований', COUNT_BIG(*) FROM dbo.Bookings
UNION ALL SELECT N'Ожидают подтверждения', COUNT_BIG(*) FROM dbo.Bookings WHERE Status=N'Pending'
UNION ALL SELECT N'Оплаченные / завершённые бронирования', COUNT_BIG(*) FROM dbo.Bookings WHERE Status IN (N'Paid',N'Completed')
UNION ALL SELECT N'Доход владельцев после комиссии, ₽', COALESCE(SUM(b.TotalPrice-b.ServiceFee),0) FROM dbo.Bookings b WHERE b.Status IN (N'Paid',N'Completed')
UNION ALL SELECT N'Количество отзывов', COUNT_BIG(*) FROM dbo.Reviews;";
        return await QueryAsync(sql);
    }

    public async Task<DataTable> GetAuditLogAsync(string role, int take = 300)
    {
        EnsureAdmin(role);
        const string sql = @"SELECT TOP (@Take) a.AuditId AS [ID], COALESCE(u.FullName,N'Системное событие') AS [Администратор], a.ActionType AS [Действие], a.Details AS [Подробности], a.CreatedAt AS [Дата и время]
FROM dbo.AdminAuditLog a LEFT JOIN dbo.Users u ON u.UserId=a.AdminUserId
ORDER BY a.CreatedAt DESC, a.AuditId DESC;";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@Take", SqlDbType.Int).Value = Math.Clamp(take, 1, 1000);
        var table = new DataTable();
        await using var reader = await cmd.ExecuteReaderAsync(); table.Load(reader);
        return table;
    }

    public async Task LogActionAsync(int adminId, string actionType, string details)
    {
        const string sql = @"INSERT INTO dbo.AdminAuditLog(AdminUserId,ActionType,Details) VALUES(@AdminId,@ActionType,@Details);";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@AdminId", SqlDbType.Int).Value = adminId;
        cmd.Parameters.Add("@ActionType", SqlDbType.NVarChar, 80).Value = actionType;
        cmd.Parameters.Add("@Details", SqlDbType.NVarChar, 1000).Value = details;
        await cmd.ExecuteNonQueryAsync();
    }

    private static async Task<DataTable> QueryAsync(string sql)
    {
        var table = new DataTable();
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        await using var reader = await cmd.ExecuteReaderAsync(); table.Load(reader);
        return table;
    }
}
