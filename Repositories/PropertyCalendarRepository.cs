using Microsoft.Data.SqlClient;
using RentHome.Data;
using System.Data;

namespace RentHome.Repositories;

public sealed class PropertyCalendarRepository
{
    public sealed record CalendarBooking(int BookingId, DateTime CheckIn, DateTime CheckOut, string Tenant, string Status);
    public sealed record CalendarBlock(int BlockId, DateTime StartDate, DateTime EndDate, string? Reason);

    public async Task<(IReadOnlyList<CalendarBooking> Bookings, IReadOnlyList<CalendarBlock> Blocks)> GetMonthAsync(int propertyId, int ownerId, DateTime month)
    {
        var bookings = new List<CalendarBooking>();
        var blocks = new List<CalendarBlock>();
        await using var cn = DbConnectionFactory.CreateConnection();
        await cn.OpenAsync();
        const string verify = "SELECT COUNT(1) FROM dbo.Properties WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId;";
        await using (var cmd = new SqlCommand(verify, cn))
        {
            cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            cmd.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            if (Convert.ToInt32(await cmd.ExecuteScalarAsync()) != 1) throw new UnauthorizedAccessException("Объявление не найдено или не принадлежит вам.");
        }
        DateTime start = new(month.Year, month.Month, 1);
        DateTime end = start.AddMonths(1);
        const string bookingSql = @"SELECT b.BookingId,b.CheckIn,b.CheckOut,u.FullName,b.Status
FROM dbo.Bookings b INNER JOIN dbo.Users u ON u.UserId=b.TenantId
WHERE b.PropertyId=@PropertyId AND b.Status IN (N'Pending',N'Confirmed',N'Paid',N'Completed')
AND b.CheckIn < @EndDate AND b.CheckOut > @StartDate ORDER BY b.CheckIn;";
        await using (var cmd = new SqlCommand(bookingSql, cn))
        {
            cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            cmd.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            cmd.Parameters.Add("@EndDate", SqlDbType.Date).Value = end;
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync()) bookings.Add(new CalendarBooking(rd.GetInt32(0), rd.GetDateTime(1), rd.GetDateTime(2), rd.GetString(3), rd.GetString(4)));
        }
        const string blockSql = @"SELECT BlockId,StartDate,EndDate,Reason FROM dbo.PropertyAvailabilityBlocks
WHERE PropertyId=@PropertyId AND StartDate < @EndDate AND EndDate > @StartDate ORDER BY StartDate;";
        await using (var cmd = new SqlCommand(blockSql, cn))
        {
            cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            cmd.Parameters.Add("@StartDate", SqlDbType.Date).Value = start;
            cmd.Parameters.Add("@EndDate", SqlDbType.Date).Value = end;
            await using var rd = await cmd.ExecuteReaderAsync();
            while (await rd.ReadAsync()) blocks.Add(new CalendarBlock(rd.GetInt32(0), rd.GetDateTime(1), rd.GetDateTime(2), rd.IsDBNull(3) ? null : rd.GetString(3)));
        }
        return (bookings, blocks);
    }

    public async Task AddBlockAsync(int propertyId, int ownerId, DateTime startDate, DateTime endDate, string? reason)
    {
        startDate = startDate.Date; endDate = endDate.Date;
        if (startDate < DateTime.Today) throw new InvalidOperationException("Нельзя закрыть даты, которые уже прошли.");
        if (endDate <= startDate) throw new InvalidOperationException("Дата окончания должна быть позже даты начала.");
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var tx = (SqlTransaction)await cn.BeginTransactionAsync(IsolationLevel.Serializable);
        const string sql = @"IF NOT EXISTS(SELECT 1 FROM dbo.Properties WITH (UPDLOCK,HOLDLOCK) WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId)
    THROW 50001,'Объявление не найдено или не принадлежит вам.',1;
IF EXISTS(SELECT 1 FROM dbo.Bookings WITH (UPDLOCK,HOLDLOCK) WHERE PropertyId=@PropertyId AND Status IN (N'Pending',N'Confirmed',N'Paid') AND CheckIn < @EndDate AND CheckOut > @StartDate)
    THROW 50002,'В выбранном периоде уже есть заявки или подтверждённые бронирования.',1;
IF EXISTS(SELECT 1 FROM dbo.PropertyAvailabilityBlocks WITH (UPDLOCK,HOLDLOCK) WHERE PropertyId=@PropertyId AND StartDate < @EndDate AND EndDate > @StartDate)
    THROW 50003,'Этот период уже полностью или частично закрыт.',1;
INSERT dbo.PropertyAvailabilityBlocks(PropertyId,StartDate,EndDate,Reason,CreatedAt) VALUES(@PropertyId,@StartDate,@EndDate,@Reason,SYSDATETIME());";
        await using var cmd = new SqlCommand(sql, cn, tx);
        cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
        cmd.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
        cmd.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate;
        cmd.Parameters.Add("@EndDate", SqlDbType.Date).Value = endDate;
        cmd.Parameters.Add("@Reason", SqlDbType.NVarChar, 250).Value = string.IsNullOrWhiteSpace(reason) ? DBNull.Value : reason.Trim();
        await cmd.ExecuteNonQueryAsync(); await tx.CommitAsync();
    }

    public async Task RemoveBlockAsync(int propertyId, int ownerId, int blockId)
    {
        const string sql = @"DELETE b FROM dbo.PropertyAvailabilityBlocks b
INNER JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
WHERE b.BlockId=@BlockId AND b.PropertyId=@PropertyId AND p.OwnerId=@OwnerId;";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@BlockId", SqlDbType.Int).Value = blockId;
        cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
        cmd.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
        if (await cmd.ExecuteNonQueryAsync() == 0) throw new InvalidOperationException("Период недоступен для удаления.");
    }
}
