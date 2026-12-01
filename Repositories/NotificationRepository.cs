using Microsoft.Data.SqlClient;
using RentHome.Auth;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class NotificationRepository
{
    public async Task<IReadOnlyList<NotificationItem>> GetAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT TOP (200) NotificationId,NotificationType,Title,Body,RelatedId,CreatedAt,IsRead
FROM dbo.Notifications WHERE UserId=@UserId ORDER BY CreatedAt DESC,NotificationId DESC;";
        var items = new List<NotificationItem>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new NotificationItem
            {
                NotificationId = reader.GetInt32(0), Type = reader.GetString(1),
                Title = reader.GetString(2), Body = reader.GetString(3),
                RelatedId = reader.IsDBNull(4) ? null : reader.GetInt32(4),
                CreatedAt = reader.GetDateTime(5), IsRead = reader.GetBoolean(6)
            });
        }
        return items;
    }

    public async Task<int> GetUnreadCountAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT COUNT(*) FROM dbo.Notifications WHERE UserId=@UserId AND IsRead=0;";
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        return Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
    }

    public async Task MarkReadAsync(int notificationId, CurrentUser user, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.Notifications SET IsRead=1 WHERE NotificationId=@Id AND UserId=@UserId;";
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = notificationId;
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task MarkAllReadAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        const string sql = "UPDATE dbo.Notifications SET IsRead=1 WHERE UserId=@UserId AND IsRead=0;";
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
