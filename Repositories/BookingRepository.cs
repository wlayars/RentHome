using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;

namespace RentHome.Repositories;

public sealed class BookingRepository
{
    public async Task<int> CreateAsync(int propertyId, int tenantId, DateTime checkIn, DateTime checkOut)
    {
        if (checkIn.Date < DateTime.Today) throw new InvalidOperationException("Дата заезда не может быть в прошлом.");
        if (checkOut.Date <= checkIn.Date) throw new InvalidOperationException("Дата выезда должна быть позже даты заезда.");

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        try
        {
            const string propertySql = @"SELECT PricePerNight FROM dbo.Properties WITH (UPDLOCK, HOLDLOCK)
WHERE PropertyId=@PropertyId AND ModerationStatus=N'Approved';";
            decimal price;
            await using (var command = new SqlCommand(propertySql, connection, transaction))
            {
                command.Parameters.AddWithValue("@PropertyId", propertyId);
                object? value = await command.ExecuteScalarAsync();
                if (value == null || value == DBNull.Value) throw new InvalidOperationException("Объявление недоступно для бронирования.");
                price = Convert.ToDecimal(value);
            }

            const string availabilitySql = @"SELECT COUNT(1) FROM dbo.PropertyAvailabilityBlocks WITH (UPDLOCK, HOLDLOCK)
WHERE PropertyId=@PropertyId AND StartDate < @CheckOut AND EndDate > @CheckIn;";
            await using (var command = new SqlCommand(availabilitySql, connection, transaction))
            {
                command.Parameters.AddWithValue("@PropertyId", propertyId);
                command.Parameters.AddWithValue("@CheckIn", checkIn.Date);
                command.Parameters.AddWithValue("@CheckOut", checkOut.Date);
                if (Convert.ToInt32(await command.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Владелец закрыл выбранные даты для бронирования. Выберите другой период.");
            }

            const string overlapSql = @"SELECT COUNT(1) FROM dbo.Bookings WITH (UPDLOCK, HOLDLOCK)
WHERE PropertyId=@PropertyId AND Status IN (N'Pending',N'Confirmed',N'Paid')
AND CheckIn < @CheckOut AND CheckOut > @CheckIn;";
            await using (var command = new SqlCommand(overlapSql, connection, transaction))
            {
                command.Parameters.AddWithValue("@PropertyId", propertyId);
                command.Parameters.AddWithValue("@CheckIn", checkIn.Date);
                command.Parameters.AddWithValue("@CheckOut", checkOut.Date);
                if (Convert.ToInt32(await command.ExecuteScalarAsync()) > 0)
                    throw new InvalidOperationException("Выбранные даты уже заняты или ожидают подтверждения. Выберите другой период.");
            }

            int nights = (checkOut.Date - checkIn.Date).Days;
            decimal fee = decimal.Round(price * nights * 0.05m, 2);
            decimal total = price * nights + fee;
            const string insertSql = @"INSERT INTO dbo.Bookings(PropertyId,TenantId,CheckIn,CheckOut,PricePerNight,ServiceFee,TotalPrice,Status)
VALUES(@PropertyId,@TenantId,@CheckIn,@CheckOut,@Price,@Fee,@Total,N'Pending');
SELECT CAST(SCOPE_IDENTITY() AS INT);";
            int bookingId;
            await using (var command = new SqlCommand(insertSql, connection, transaction))
            {
                command.Parameters.AddWithValue("@PropertyId", propertyId);
                command.Parameters.AddWithValue("@TenantId", tenantId);
                command.Parameters.AddWithValue("@CheckIn", checkIn.Date);
                command.Parameters.AddWithValue("@CheckOut", checkOut.Date);
                command.Parameters.AddWithValue("@Price", price);
                command.Parameters.AddWithValue("@Fee", fee);
                command.Parameters.AddWithValue("@Total", total);
                bookingId = Convert.ToInt32(await command.ExecuteScalarAsync());
            }
            await transaction.CommitAsync();
            return bookingId;
        }
        catch { await transaction.RollbackAsync(); throw; }
    }

    public async Task<List<BookingListing>> GetForTenantAsync(int tenantId)
    {
        const string sql = @"SELECT b.BookingId,b.PropertyId,p.Title,c.Name,p.Address,b.CheckIn,b.CheckOut,b.Nights,
 b.PricePerNight,b.ServiceFee,b.TotalPrice,b.Status,b.CreatedAt
FROM dbo.Bookings b JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
JOIN dbo.Cities c ON c.CityId=p.CityId WHERE b.TenantId=@TenantId ORDER BY b.CreatedAt DESC;";
        var result = new List<BookingListing>();
        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@TenantId", tenantId);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync()) result.Add(new BookingListing
        {
            BookingId=reader.GetInt32(0), PropertyId=reader.GetInt32(1), PropertyTitle=reader.GetString(2), City=reader.GetString(3),
            Address=reader.GetString(4), CheckIn=reader.GetDateTime(5), CheckOut=reader.GetDateTime(6), Nights=reader.GetInt32(7),
            PricePerNight=reader.GetDecimal(8), ServiceFee=reader.GetDecimal(9), TotalPrice=reader.GetDecimal(10),
            Status=reader.GetString(11), CreatedAt=reader.GetDateTime(12)
        });
        return result;
    }

    public async Task CancelAsync(int bookingId, int tenantId)
    {
        const string sql = @"UPDATE dbo.Bookings SET Status=N'Cancelled' WHERE BookingId=@Id AND TenantId=@TenantId AND Status=N'Pending';";
        await using var connection=DbConnectionFactory.CreateConnection(); await connection.OpenAsync();
        await using var command=new SqlCommand(sql,connection);
        command.Parameters.AddWithValue("@Id",bookingId); command.Parameters.AddWithValue("@TenantId",tenantId);
        if(await command.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Отменить можно только свою заявку со статусом «Ожидает подтверждения».");
    }
}
