using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class OverviewRepository
{
    public async Task<(int Properties, int Bookings, int Favorites, IReadOnlyList<PropertyListing> Featured)> GetOverviewAsync(
        int? userId, CancellationToken cancellationToken = default)
    {
        const string statsSql = @"
SELECT
 (SELECT COUNT(*) FROM dbo.Properties p INNER JOIN dbo.Users u ON u.UserId=p.OwnerId
  WHERE p.ModerationStatus=N'Approved' AND u.IsBlocked=0) AS ActiveProperties,
 (SELECT COUNT(*) FROM dbo.Bookings) AS TotalBookings,
 (SELECT COUNT(*) FROM dbo.Favorites WHERE (@UserId IS NOT NULL AND TenantId=@UserId)) AS UserFavorites;";

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int properties;
        int bookings;
        int favorites;
        await using (var command = new SqlCommand(statsSql, connection))
        {
            command.Parameters.Add("@UserId", SqlDbType.Int).Value = (object?)userId ?? DBNull.Value;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            await reader.ReadAsync(cancellationToken);
            properties = reader.GetInt32(0);
            bookings = reader.GetInt32(1);
            favorites = reader.GetInt32(2);
        }

        const string featuredSql = @"
SELECT TOP (3) p.PropertyId, p.OwnerId, u.FullName, c.Name, p.Title,
       COALESCE(p.Description,N''), p.Address, p.PricePerNight, p.Rooms, p.Guests, p.MainPhotoPath
FROM dbo.Properties p
INNER JOIN dbo.Users u ON u.UserId=p.OwnerId
INNER JOIN dbo.Cities c ON c.CityId=p.CityId
WHERE p.ModerationStatus=N'Approved' AND u.IsBlocked=0
ORDER BY p.CreatedAt DESC, p.PropertyId DESC;";

        var featured = new List<PropertyListing>();
        await using (var command = new SqlCommand(featuredSql, connection))
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                featured.Add(new PropertyListing
                {
                    PropertyId = reader.GetInt32(0),
                    OwnerId = reader.GetInt32(1),
                    OwnerName = reader.GetString(2),
                    City = reader.GetString(3),
                    Title = reader.GetString(4),
                    Description = reader.GetString(5),
                    Address = reader.GetString(6),
                    PricePerNight = reader.GetDecimal(7),
                    Rooms = reader.GetByte(8),
                    Guests = reader.GetByte(9),
                    MainPhotoPath = reader.IsDBNull(10) ? null : reader.GetString(10)
                });
            }
        }

        return (properties, bookings, favorites, featured);
    }
}
