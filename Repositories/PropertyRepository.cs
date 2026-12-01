using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class PropertyRepository
{
    public async Task<IReadOnlyList<string>> GetCitiesAsync(CancellationToken cancellationToken = default)
    {
        const string sql = "SELECT Name FROM dbo.Cities ORDER BY Name;";
        var result = new List<string>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) result.Add(reader.GetString(0));
        return result;
    }

    public async Task<IReadOnlyList<PropertyListing>> SearchAsync(
        PropertyCatalogFilter filter, CancellationToken cancellationToken = default)
    {
        string orderBy = filter.SortBy switch
        {
            "price_asc" => "p.PricePerNight ASC, p.CreatedAt DESC",
            "price_desc" => "p.PricePerNight DESC, p.CreatedAt DESC",
            "rooms" => "p.Rooms DESC, p.CreatedAt DESC",
            _ => "p.CreatedAt DESC"
        };

        string sql = $@"
SELECT p.PropertyId, p.OwnerId, u.FullName AS OwnerName, c.Name AS City,
       p.Title, COALESCE(p.Description, N'') AS Description, p.Address,
       p.PricePerNight, p.Rooms, p.Guests, p.MainPhotoPath
FROM dbo.Properties p
INNER JOIN dbo.Users u ON u.UserId = p.OwnerId
INNER JOIN dbo.Cities c ON c.CityId = p.CityId
WHERE p.ModerationStatus = N'Approved'
  AND u.IsBlocked = 0
  AND (@Search IS NULL OR p.Title LIKE @Search OR p.Address LIKE @Search OR c.Name LIKE @Search OR u.FullName LIKE @Search)
  AND (@City IS NULL OR c.Name = @City)
  AND (@MinPrice IS NULL OR p.PricePerNight >= @MinPrice)
  AND (@MaxPrice IS NULL OR p.PricePerNight <= @MaxPrice)
  AND (@Rooms IS NULL OR p.Rooms = @Rooms)
ORDER BY {orderBy};";

        var items = new List<PropertyListing>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        string search = filter.SearchText?.Trim() ?? "";
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 350).Value =
            string.IsNullOrWhiteSpace(search) ? DBNull.Value : $"%{search}%";
        command.Parameters.Add("@City", SqlDbType.NVarChar, 100).Value =
            string.IsNullOrWhiteSpace(filter.City) || filter.City == "Все города" ? DBNull.Value : filter.City;
        command.Parameters.Add("@MinPrice", SqlDbType.Decimal).Value = (object?)filter.MinPrice ?? DBNull.Value;
        command.Parameters.Add("@MaxPrice", SqlDbType.Decimal).Value = (object?)filter.MaxPrice ?? DBNull.Value;
        command.Parameters.Add("@Rooms", SqlDbType.Int).Value = (object?)filter.Rooms ?? DBNull.Value;

        var propertyIds = new List<int>();
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                var item = new PropertyListing
                {
                    PropertyId = reader.GetInt32(0), OwnerId = reader.GetInt32(1),
                    OwnerName = reader.GetString(2), City = reader.GetString(3),
                    Title = reader.GetString(4), Description = reader.GetString(5),
                    Address = reader.GetString(6), PricePerNight = reader.GetDecimal(7),
                    Rooms = reader.GetByte(8), Guests = reader.GetByte(9),
                    MainPhotoPath = reader.IsDBNull(10) ? null : reader.GetString(10)
                };
                items.Add(item);
                propertyIds.Add(item.PropertyId);
            }
        }

        if (propertyIds.Count == 0) return items;
        var amenities = await GetAmenitiesAsync(connection, propertyIds, cancellationToken);
        return items.Select(p => new PropertyListing
        {
            PropertyId = p.PropertyId, OwnerId = p.OwnerId, OwnerName = p.OwnerName,
            City = p.City, Title = p.Title, Description = p.Description, Address = p.Address,
            PricePerNight = p.PricePerNight, Rooms = p.Rooms, Guests = p.Guests,
            MainPhotoPath = p.MainPhotoPath,
            Amenities = amenities.TryGetValue(p.PropertyId, out var values) ? values : Array.Empty<string>()
        }).ToList();
    }

    public async Task<PropertyListing?> GetByIdAsync(int propertyId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
SELECT p.PropertyId, p.OwnerId, u.FullName, c.Name, p.Title,
       COALESCE(p.Description, N''), p.Address, p.PricePerNight,
       p.Rooms, p.Guests, p.MainPhotoPath
FROM dbo.Properties p
INNER JOIN dbo.Users u ON u.UserId = p.OwnerId
INNER JOIN dbo.Cities c ON c.CityId = p.CityId
WHERE p.PropertyId = @PropertyId AND p.ModerationStatus = N'Approved' AND u.IsBlocked = 0;";

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        PropertyListing? property = null;
        await using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken))
            {
                property = new PropertyListing
                {
                    PropertyId = reader.GetInt32(0), OwnerId = reader.GetInt32(1),
                    OwnerName = reader.GetString(2), City = reader.GetString(3),
                    Title = reader.GetString(4), Description = reader.GetString(5),
                    Address = reader.GetString(6), PricePerNight = reader.GetDecimal(7),
                    Rooms = reader.GetByte(8), Guests = reader.GetByte(9),
                    MainPhotoPath = reader.IsDBNull(10) ? null : reader.GetString(10)
                };
            }
        }
        if (property == null) return null;
        var amenities = await GetAmenitiesAsync(connection, new[] { propertyId }, cancellationToken);
        return new PropertyListing
        {
            PropertyId = property.PropertyId, OwnerId = property.OwnerId, OwnerName = property.OwnerName,
            City = property.City, Title = property.Title, Description = property.Description,
            Address = property.Address, PricePerNight = property.PricePerNight,
            Rooms = property.Rooms, Guests = property.Guests, MainPhotoPath = property.MainPhotoPath,
            Amenities = amenities.TryGetValue(propertyId, out var values) ? values : Array.Empty<string>()
        };
    }

    private static async Task<Dictionary<int, List<string>>> GetAmenitiesAsync(
        SqlConnection connection, IReadOnlyCollection<int> propertyIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<int, List<string>>();
        var parameters = propertyIds.Select((_, i) => $"@id{i}").ToArray();
        string sql = $@"SELECT pa.PropertyId, a.Name
FROM dbo.PropertyAmenities pa
INNER JOIN dbo.Amenities a ON a.AmenityId = pa.AmenityId
WHERE pa.PropertyId IN ({string.Join(",", parameters)})
ORDER BY a.Name;";
        await using var command = new SqlCommand(sql, connection);
        int index = 0;
        foreach (int id in propertyIds) command.Parameters.Add(parameters[index++], SqlDbType.Int).Value = id;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            int id = reader.GetInt32(0);
            if (!result.TryGetValue(id, out var list)) result[id] = list = new List<string>();
            list.Add(reader.GetString(1));
        }
        return result;
    }
}
