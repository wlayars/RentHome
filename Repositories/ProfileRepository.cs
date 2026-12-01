using Microsoft.Data.SqlClient;
using RentHome.Auth;
using RentHome.Data;

namespace RentHome.Repositories;

public sealed class ProfileRepository
{
    public async Task<CurrentUser> GetProfileAsync(int userId, CancellationToken cancellationToken = default)
    {
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        const string sql = "SELECT UserId, FullName, Email, Phone, Role, AvatarPath FROM dbo.Users WHERE UserId=@UserId AND IsBlocked=0;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@UserId", userId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("Профиль не найден или аккаунт заблокирован.");
        return new CurrentUser(
            reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
            reader.IsDBNull(3) ? null : reader.GetString(3), reader.GetString(4),
            reader.IsDBNull(5) ? null : reader.GetString(5));
    }

    public async Task UpdateProfileAsync(int userId, string fullName, string? phone, string? avatarPath,
        CancellationToken cancellationToken = default)
    {
        fullName = fullName.Trim();
        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        if (fullName.Length < 3 || fullName.Length > 150)
            throw new ArgumentException("ФИО должно содержать от 3 до 150 символов.");
        if (phone?.Length > 30)
            throw new ArgumentException("Телефон не должен превышать 30 символов.");

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        const string sql = "UPDATE dbo.Users SET FullName=@FullName, Phone=@Phone, AvatarPath=@AvatarPath WHERE UserId=@UserId AND IsBlocked=0;";
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@FullName", fullName);
        command.Parameters.AddWithValue("@Phone", (object?)phone ?? DBNull.Value);
        command.Parameters.AddWithValue("@AvatarPath", (object?)avatarPath ?? DBNull.Value);
        command.Parameters.AddWithValue("@UserId", userId);
        if (await command.ExecuteNonQueryAsync(cancellationToken) == 0)
            throw new InvalidOperationException("Не удалось сохранить профиль: пользователь не найден или заблокирован.");
    }
}
