using Microsoft.Data.SqlClient;
using RentHome.Data;

namespace RentHome.Auth;

public sealed class AuthService
{
    public async Task<(CurrentUser? User, string? Error)> RegisterAsync(
        string fullName, string email, string? phone, string password, string role,
        CancellationToken cancellationToken = default)
    {
        fullName = fullName.Trim();
        email = email.Trim().ToLowerInvariant();
        phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();

        if (fullName.Length < 3) return (null, "Укажите ФИО (не менее 3 символов).");
        if (!IsValidEmail(email)) return (null, "Введите корректный адрес электронной почты.");
        if (password.Length < 8) return (null, "Пароль должен содержать не менее 8 символов.");
        if (role is not ("Tenant" or "Landlord")) return (null, "Выберите корректную роль.");

        try
        {
            await using var connection = DbConnectionFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            const string sql = """
                INSERT INTO dbo.Users (FullName, Email, PasswordHash, Phone, Role)
                OUTPUT INSERTED.UserId
                VALUES (@FullName, @Email, @PasswordHash, @Phone, @Role);
                """;
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@FullName", fullName);
            command.Parameters.AddWithValue("@Email", email);
            command.Parameters.AddWithValue("@PasswordHash", PasswordHasher.Hash(password));
            command.Parameters.AddWithValue("@Phone", (object?)phone ?? DBNull.Value);
            command.Parameters.AddWithValue("@Role", role);
            int id = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
            return (new CurrentUser(id, fullName, email, phone, role), null);
        }
        catch (SqlException ex) when (ex.Number is 2601 or 2627)
        {
            return (null, "Пользователь с такой электронной почтой уже зарегистрирован.");
        }
        catch (SqlException ex) when (ex.Number == 208)
        {
            return (null, "Таблица Users не найдена. Выполните SQL-скрипт создания базы данных.");
        }
        catch (Exception ex) { return (null, "Не удалось создать аккаунт: " + ex.Message); }
    }

    public async Task<(CurrentUser? User, string? Error)> LoginAsync(
        string email, string password, CancellationToken cancellationToken = default)
    {
        email = email.Trim().ToLowerInvariant();
        if (email.Length == 0 || password.Length == 0) return (null, "Введите почту и пароль.");

        try
        {
            await using var connection = DbConnectionFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);
            const string sql = """
                SELECT UserId, FullName, Email, Phone, Role, PasswordHash, IsBlocked, AvatarPath
                FROM dbo.Users WHERE Email = @Email;
                """;
            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Email", email);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken))
                return (null, "Неверная электронная почта или пароль.");

            if (!PasswordHasher.Verify(password, reader.GetString(reader.GetOrdinal("PasswordHash"))))
                return (null, "Неверная электронная почта или пароль.");
            if (reader.GetBoolean(reader.GetOrdinal("IsBlocked")))
                return (null, "Аккаунт заблокирован. Обратитесь к администратору.");

            var user = new CurrentUser(
                reader.GetInt32(reader.GetOrdinal("UserId")),
                reader.GetString(reader.GetOrdinal("FullName")),
                reader.GetString(reader.GetOrdinal("Email")),
                reader.IsDBNull(reader.GetOrdinal("Phone")) ? null : reader.GetString(reader.GetOrdinal("Phone")),
                reader.GetString(reader.GetOrdinal("Role")),
                reader.IsDBNull(reader.GetOrdinal("AvatarPath")) ? null : reader.GetString(reader.GetOrdinal("AvatarPath")));
            return (user, null);
        }
        catch (SqlException ex) when (ex.Number == 208)
        {
            return (null, "Таблица Users не найдена. Выполните SQL-скрипт создания базы данных.");
        }
        catch (Exception ex) { return (null, "Не удалось выполнить вход: " + ex.Message); }
    }

    private static bool IsValidEmail(string email)
    {
        try { return new System.Net.Mail.MailAddress(email).Address == email && email.Length <= 256; }
        catch { return false; }
    }
}
