using Microsoft.Data.SqlClient;
using System.Text.Json;

namespace RentHome.Data;

/// <summary>
/// Reads the SQL Server connection string from appsettings.json.
/// Keep credentials out of source code; for local development use Windows authentication.
/// </summary>
public static class DbConnectionFactory
{
    private static readonly Lazy<string> ConnectionString = new(LoadConnectionString);

    public static SqlConnection CreateConnection() => new(ConnectionString.Value);

    public static async Task<bool> TestConnectionAsync(CancellationToken cancellationToken = default)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT DB_NAME()", connection);
        var databaseName = (string?)await command.ExecuteScalarAsync(cancellationToken);
        return string.Equals(databaseName, "RentHomeDb", StringComparison.OrdinalIgnoreCase);
    }

    private static string LoadConnectionString()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        if (!File.Exists(path))
            throw new FileNotFoundException(
                "Не найден appsettings.json. Проверьте, что файл находится рядом с RentHome.exe.", path);

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (!document.RootElement.TryGetProperty("ConnectionStrings", out var section) ||
            !section.TryGetProperty("RentHomeDb", out var value))
            throw new InvalidOperationException(
                "В appsettings.json не найдена строка ConnectionStrings:RentHomeDb.");

        var connectionString = value.GetString();
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Строка подключения RentHomeDb пустая.");

        return connectionString;
    }
}
