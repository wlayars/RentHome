using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class LandlordRepository
{
    public async Task<IReadOnlyList<string>> GetCitiesAsync()
    {
        var result = new List<string>();
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand("SELECT Name FROM dbo.Cities ORDER BY Name", cn);
        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync()) result.Add(rd.GetString(0));
        return result;
    }

    public async Task<IReadOnlyList<PropertyListing>> GetMyPropertiesAsync(int ownerId)
    {
        const string sql = @"SELECT p.PropertyId,p.OwnerId,u.FullName,c.Name,p.Title,COALESCE(p.Description,N''),p.Address,p.PricePerNight,p.Rooms,p.Guests,p.MainPhotoPath,p.ModerationStatus
FROM dbo.Properties p JOIN dbo.Users u ON u.UserId=p.OwnerId JOIN dbo.Cities c ON c.CityId=p.CityId
WHERE p.OwnerId=@OwnerId ORDER BY p.CreatedAt DESC;";
        var list = new List<PropertyListing>();
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn); cmd.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync()) list.Add(new PropertyListing {
            PropertyId=rd.GetInt32(0), OwnerId=rd.GetInt32(1), OwnerName=rd.GetString(2), City=rd.GetString(3),
            Title=rd.GetString(4), Description=rd.GetString(5), Address=rd.GetString(6), PricePerNight=rd.GetDecimal(7),
            Rooms=rd.GetByte(8), Guests=rd.GetByte(9), MainPhotoPath=rd.IsDBNull(10)?null:rd.GetString(10),
            ModerationStatus=rd.GetString(11)
        });
        return list;
    }

    public async Task SaveAsync(int ownerId, int? propertyId, int cityId, string title, string description, string address, decimal price, int rooms, int guests, string? photo)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(address)) throw new InvalidOperationException("Укажите название и адрес объекта.");
        if (price <= 0 || rooms < 1 || guests < 1) throw new InvalidOperationException("Цена, количество комнат и гостей должны быть больше нуля.");
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        if (propertyId is null)
        {
            const string sql = @"INSERT INTO dbo.Properties(OwnerId,CityId,Title,Description,Address,PricePerNight,Rooms,Guests,MainPhotoPath,ModerationStatus)
VALUES(@OwnerId,@CityId,@Title,@Description,@Address,@Price,@Rooms,@Guests,@Photo,N'Pending');";
            await using var cmd = new SqlCommand(sql, cn); AddFields(cmd, ownerId, cityId, title, description, address, price, rooms, guests, photo); await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            const string sql = @"UPDATE dbo.Properties SET CityId=@CityId,Title=@Title,Description=@Description,Address=@Address,PricePerNight=@Price,Rooms=@Rooms,Guests=@Guests,MainPhotoPath=@Photo,ModerationStatus=N'Pending'
WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId;";
            await using var cmd = new SqlCommand(sql, cn); AddFields(cmd, ownerId, cityId, title, description, address, price, rooms, guests, photo);
            cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value=propertyId.Value;
            if (await cmd.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Объявление не найдено или не принадлежит вам.");
        }
    }

    private static void AddFields(SqlCommand cmd,int ownerId,int cityId,string title,string description,string address,decimal price,int rooms,int guests,string? photo)
    {
        cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId; cmd.Parameters.Add("@CityId",SqlDbType.Int).Value=cityId;
        cmd.Parameters.Add("@Title",SqlDbType.NVarChar,180).Value=title.Trim(); cmd.Parameters.Add("@Description",SqlDbType.NVarChar,-1).Value=string.IsNullOrWhiteSpace(description)?DBNull.Value:description.Trim();
        cmd.Parameters.Add("@Address",SqlDbType.NVarChar,300).Value=address.Trim(); var priceParameter=cmd.Parameters.Add("@Price",SqlDbType.Decimal); priceParameter.Precision=12; priceParameter.Scale=2; priceParameter.Value=price;
        cmd.Parameters.Add("@Rooms",SqlDbType.TinyInt).Value=rooms; cmd.Parameters.Add("@Guests",SqlDbType.TinyInt).Value=guests;
        cmd.Parameters.Add("@Photo",SqlDbType.NVarChar,500).Value=(object?)photo??DBNull.Value;
    }

    public async Task DeleteAsync(int propertyId,int ownerId)
    {
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd=new SqlCommand(@"IF EXISTS(SELECT 1 FROM dbo.Bookings WHERE PropertyId=@Id)
 THROW 50001,'Нельзя удалить объект, по которому уже есть бронирования. При необходимости отредактируйте объявление.',1;
DELETE FROM dbo.Favorites WHERE PropertyId=@Id;
DELETE FROM dbo.Properties WHERE PropertyId=@Id AND OwnerId=@OwnerId;",cn);
        cmd.Parameters.Add("@Id",SqlDbType.Int).Value=propertyId; cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId;
        if(await cmd.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Объект не найден или не принадлежит вам.");
    }

    public async Task<DataTable> GetIncomingBookingsAsync(int ownerId)
    {
        const string sql=@"SELECT b.BookingId AS [№],p.Title AS [Объект],u.FullName AS [Арендатор],u.Phone AS [Телефон],b.CheckIn AS [Заезд],b.CheckOut AS [Выезд],b.Nights AS [Ночей],b.TotalPrice AS [Сумма, ₽],b.Status AS [Статус]
FROM dbo.Bookings b JOIN dbo.Properties p ON p.PropertyId=b.PropertyId JOIN dbo.Users u ON u.UserId=b.TenantId
WHERE p.OwnerId=@OwnerId ORDER BY b.CreatedAt DESC;";
        var table=new DataTable(); await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd=new SqlCommand(sql,cn); cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId;
        await using var rd=await cmd.ExecuteReaderAsync(); table.Load(rd); return table;
    }

    public async Task SetBookingStatusAsync(int bookingId,int ownerId,string status)
    {
        if(status is not ("Confirmed" or "Rejected")) throw new ArgumentOutOfRangeException(nameof(status));
        const string sql=@"UPDATE b SET Status=@Status FROM dbo.Bookings b JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
WHERE b.BookingId=@BookingId AND p.OwnerId=@OwnerId AND b.Status=N'Pending';";
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync(); await using var cmd=new SqlCommand(sql,cn);
        cmd.Parameters.Add("@Status",SqlDbType.NVarChar,30).Value=status; cmd.Parameters.Add("@BookingId",SqlDbType.Int).Value=bookingId; cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId;
        if(await cmd.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Заявка уже обработана или недоступна.");
    }
}
