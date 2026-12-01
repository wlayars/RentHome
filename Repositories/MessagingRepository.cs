using Microsoft.Data.SqlClient;
using RentHome.Auth;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class MessagingRepository
{
    public async Task<IReadOnlyList<MessageThread>> GetThreadsAsync(CurrentUser user, CancellationToken cancellationToken = default)
    {
        const string sql = @"
;WITH Threads AS
(
    SELECT DISTINCT PropertyId, TenantId, LandlordId
    FROM dbo.Messages
    WHERE (@Role=N'Tenant' AND TenantId=@UserId)
       OR (@Role IN (N'Landlord',N'Admin') AND LandlordId=@UserId)
)
SELECT t.PropertyId, t.TenantId, t.LandlordId, p.Title,
       otherUser.FullName, lastMessage.MessageText, lastMessage.CreatedAt,
       unread.UnreadCount
FROM Threads t
INNER JOIN dbo.Properties p ON p.PropertyId=t.PropertyId
INNER JOIN dbo.Users otherUser ON otherUser.UserId=
    CASE WHEN @Role=N'Tenant' THEN t.LandlordId ELSE t.TenantId END
OUTER APPLY
(
    SELECT TOP (1) m.MessageText, m.CreatedAt
    FROM dbo.Messages m
    WHERE m.PropertyId=t.PropertyId AND m.TenantId=t.TenantId AND m.LandlordId=t.LandlordId
    ORDER BY m.MessageId DESC
) lastMessage
OUTER APPLY
(
    SELECT COUNT(*) AS UnreadCount
    FROM dbo.Messages m
    WHERE m.PropertyId=t.PropertyId AND m.TenantId=t.TenantId AND m.LandlordId=t.LandlordId
      AND m.SenderId<>@UserId AND m.IsRead=0
) unread
ORDER BY lastMessage.CreatedAt DESC;";

        var result = new List<MessageThread>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        command.Parameters.Add("@Role", SqlDbType.NVarChar, 30).Value = user.Role;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(new MessageThread(
                reader.GetInt32(0), reader.GetInt32(1), reader.GetInt32(2),
                reader.GetString(3), reader.GetString(4), reader.GetString(5),
                reader.GetDateTime(6), reader.GetInt32(7)));
        }
        return result;
    }

    public async Task<IReadOnlyList<ChatMessage>> GetMessagesAsync(
        MessageThread thread, CurrentUser user, CancellationToken cancellationToken = default)
    {
        EnsureParticipant(thread, user);
        const string sql = @"
SELECT m.MessageId, m.SenderId, u.FullName, m.MessageText, m.CreatedAt
FROM dbo.Messages m
INNER JOIN dbo.Users u ON u.UserId=m.SenderId
WHERE m.PropertyId=@PropertyId AND m.TenantId=@TenantId AND m.LandlordId=@LandlordId
ORDER BY m.MessageId;";

        var result = new List<ChatMessage>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddThreadParameters(command, thread);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            int senderId = reader.GetInt32(1);
            result.Add(new ChatMessage(reader.GetInt32(0), senderId, reader.GetString(2),
                reader.GetString(3), reader.GetDateTime(4), senderId == user.UserId));
        }
        return result;
    }

    public async Task MarkAsReadAsync(MessageThread thread, CurrentUser user, CancellationToken cancellationToken = default)
    {
        EnsureParticipant(thread, user);
        const string sql = @"
UPDATE dbo.Messages SET IsRead=1
WHERE PropertyId=@PropertyId AND TenantId=@TenantId AND LandlordId=@LandlordId
  AND SenderId<>@UserId AND IsRead=0;";
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddThreadParameters(command, thread);
        command.Parameters.Add("@UserId", SqlDbType.Int).Value = user.UserId;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task SendMessageAsync(MessageThread thread, CurrentUser user, string message,
        CancellationToken cancellationToken = default)
    {
        EnsureParticipant(thread, user);
        message = message.Trim();
        if (message.Length == 0) throw new ArgumentException("Введите текст сообщения.");
        if (message.Length > 2000) throw new ArgumentException("Сообщение не должно превышать 2000 символов.");

        const string sql = @"
INSERT INTO dbo.Messages (PropertyId, TenantId, LandlordId, SenderId, MessageText)
SELECT @PropertyId, @TenantId, @LandlordId, @SenderId, @MessageText
FROM dbo.Properties p
INNER JOIN dbo.Users tenant ON tenant.UserId=@TenantId AND tenant.Role=N'Tenant' AND tenant.IsBlocked=0
INNER JOIN dbo.Users landlord ON landlord.UserId=@LandlordId AND landlord.Role IN (N'Landlord',N'Admin') AND landlord.IsBlocked=0
WHERE p.PropertyId=@PropertyId AND p.OwnerId=@LandlordId AND @SenderId IN (@TenantId, @LandlordId);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        AddThreadParameters(command, thread);
        command.Parameters.Add("@SenderId", SqlDbType.Int).Value = user.UserId;
        command.Parameters.Add("@MessageText", SqlDbType.NVarChar, 2000).Value = message;
        object? id = await command.ExecuteScalarAsync(cancellationToken);
        if (id == null || id == DBNull.Value)
            throw new InvalidOperationException("Не удалось отправить сообщение. Проверьте, что объявление и аккаунты доступны.");
    }

    private static void EnsureParticipant(MessageThread thread, CurrentUser user)
    {
        bool valid = user.Role == "Tenant" && user.UserId == thread.TenantId
                  || (user.Role is "Landlord" or "Admin") && user.UserId == thread.LandlordId;
        if (!valid) throw new UnauthorizedAccessException("У вас нет доступа к этой переписке.");
    }

    private static void AddThreadParameters(SqlCommand command, MessageThread thread)
    {
        command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = thread.PropertyId;
        command.Parameters.Add("@TenantId", SqlDbType.Int).Value = thread.TenantId;
        command.Parameters.Add("@LandlordId", SqlDbType.Int).Value = thread.LandlordId;
    }
}
