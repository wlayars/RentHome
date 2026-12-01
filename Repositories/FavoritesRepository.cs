using Microsoft.Data.SqlClient;
using RentHome.Data;
using System.Data;

namespace RentHome.Repositories;

public sealed class FavoritesRepository
{
    public async Task<HashSet<int>> GetPropertyIdsAsync(int tenantId, CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT PropertyId FROM dbo.Favorites WHERE TenantId = @TenantId;";
        var result = new HashSet<int>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TenantId", SqlDbType.Int).Value = tenantId;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) result.Add(reader.GetInt32(0));
        return result;
    }

    public async Task<bool> ToggleAsync(int tenantId, int propertyId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
IF EXISTS (SELECT 1 FROM dbo.Favorites WHERE TenantId = @TenantId AND PropertyId = @PropertyId)
BEGIN
    DELETE FROM dbo.Favorites WHERE TenantId = @TenantId AND PropertyId = @PropertyId;
    SELECT CAST(0 AS bit);
END
ELSE
BEGIN
    INSERT INTO dbo.Favorites (TenantId, PropertyId) VALUES (@TenantId, @PropertyId);
    SELECT CAST(1 AS bit);
END;";
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TenantId", SqlDbType.Int).Value = tenantId;
        command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
        return (bool)(await command.ExecuteScalarAsync(cancellationToken) ?? false);
    }
}
