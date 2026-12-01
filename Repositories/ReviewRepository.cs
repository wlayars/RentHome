using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class ReviewRepository
{
    public async Task<List<ReviewBookingOption>> GetBookingsToReviewAsync(int tenantId)
    {
        const string sql = @"-- Завершённые по дате выезда подтверждённые/оплаченные брони
UPDATE dbo.Bookings
SET Status=N'Completed'
WHERE Status IN (N'Confirmed',N'Paid')
  AND CheckOut < CONVERT(date, GETDATE());

SELECT b.BookingId,b.PropertyId,p.Title,b.CheckIn,b.CheckOut
FROM dbo.Bookings b JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
LEFT JOIN dbo.Reviews r ON r.BookingId=b.BookingId
WHERE b.TenantId=@TenantId AND b.Status=N'Completed' AND r.ReviewId IS NULL
ORDER BY b.CheckOut DESC;";
        var result = new List<ReviewBookingOption>();
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn); cmd.Parameters.Add("@TenantId", SqlDbType.Int).Value = tenantId;
        await using var rd = await cmd.ExecuteReaderAsync();
        while (await rd.ReadAsync()) result.Add(new ReviewBookingOption { BookingId=rd.GetInt32(0), PropertyId=rd.GetInt32(1), PropertyTitle=rd.GetString(2), CheckIn=rd.GetDateTime(3), CheckOut=rd.GetDateTime(4) });
        return result;
    }

    public async Task<List<PropertyReview>> GetMyReviewsAsync(int tenantId)
    {
        const string sql = @"SELECT r.ReviewId,r.PropertyId,p.Title,r.Rating,r.ReviewText,r.CreatedAt,r.OwnerReply
FROM dbo.Reviews r JOIN dbo.Properties p ON p.PropertyId=r.PropertyId
WHERE r.TenantId=@TenantId ORDER BY r.CreatedAt DESC;";
        var result = new List<PropertyReview>();
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd = new SqlCommand(sql, cn); cmd.Parameters.Add("@TenantId", SqlDbType.Int).Value=tenantId;
        await using var rd=await cmd.ExecuteReaderAsync();
        while(await rd.ReadAsync()) result.Add(new PropertyReview { ReviewId=rd.GetInt32(0),PropertyId=rd.GetInt32(1),PropertyTitle=rd.GetString(2),Rating=rd.GetByte(3),ReviewText=rd.IsDBNull(4)?"":rd.GetString(4),CreatedAt=rd.GetDateTime(5),OwnerReply=rd.IsDBNull(6)?null:rd.GetString(6) });
        return result;
    }

    public async Task<List<PropertyReview>> GetReviewsForOwnerAsync(int ownerId, bool admin)
    {
        const string sql = @"SELECT r.ReviewId,r.PropertyId,p.Title,u.FullName,r.Rating,r.ReviewText,r.CreatedAt,r.OwnerReply
FROM dbo.Reviews r JOIN dbo.Properties p ON p.PropertyId=r.PropertyId JOIN dbo.Users u ON u.UserId=r.TenantId
WHERE (@IsAdmin=1 OR p.OwnerId=@OwnerId) ORDER BY r.CreatedAt DESC;";
        var result=new List<PropertyReview>();
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd=new SqlCommand(sql,cn); cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId; cmd.Parameters.Add("@IsAdmin",SqlDbType.Bit).Value=admin;
        await using var rd=await cmd.ExecuteReaderAsync();
        while(await rd.ReadAsync()) result.Add(new PropertyReview { ReviewId=rd.GetInt32(0),PropertyId=rd.GetInt32(1),PropertyTitle=rd.GetString(2),TenantName=rd.GetString(3),Rating=rd.GetByte(4),ReviewText=rd.IsDBNull(5)?"":rd.GetString(5),CreatedAt=rd.GetDateTime(6),OwnerReply=rd.IsDBNull(7)?null:rd.GetString(7) });
        return result;
    }

    public async Task CreateAsync(int bookingId,int tenantId,byte rating,string? reviewText)
    {
        if(rating<1||rating>5) throw new InvalidOperationException("Оценка должна быть от 1 до 5.");
        const string sql=@"-- Автоматически завершаем аренды, дата выезда которых уже прошла
UPDATE dbo.Bookings
SET Status=N'Completed'
WHERE Status IN (N'Confirmed',N'Paid')
  AND CheckOut < CONVERT(date, GETDATE());

INSERT INTO dbo.Reviews(BookingId,PropertyId,TenantId,Rating,ReviewText)
SELECT b.BookingId,b.PropertyId,b.TenantId,@Rating,@Text FROM dbo.Bookings b
WHERE b.BookingId=@BookingId AND b.TenantId=@TenantId AND b.Status=N'Completed'
AND NOT EXISTS(SELECT 1 FROM dbo.Reviews r WHERE r.BookingId=b.BookingId);";
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync(); await using var cmd=new SqlCommand(sql,cn);
        cmd.Parameters.Add("@Rating",SqlDbType.TinyInt).Value=rating; cmd.Parameters.Add("@Text",SqlDbType.NVarChar,2000).Value=string.IsNullOrWhiteSpace(reviewText)?DBNull.Value:reviewText.Trim();
        cmd.Parameters.Add("@BookingId",SqlDbType.Int).Value=bookingId; cmd.Parameters.Add("@TenantId",SqlDbType.Int).Value=tenantId;
        if(await cmd.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Отзыв можно оставить только по завершённой аренде и один раз.");
    }

    public async Task ReplyAsync(int reviewId,int ownerId,bool admin,string reply)
    {
        if(string.IsNullOrWhiteSpace(reply)) throw new InvalidOperationException("Введите текст ответа.");
        const string sql=@"UPDATE r SET OwnerReply=@Reply,OwnerReplyAt=SYSUTCDATETIME()
FROM dbo.Reviews r JOIN dbo.Properties p ON p.PropertyId=r.PropertyId
WHERE r.ReviewId=@ReviewId AND (@IsAdmin=1 OR p.OwnerId=@OwnerId);";
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync(); await using var cmd=new SqlCommand(sql,cn);
        cmd.Parameters.Add("@Reply",SqlDbType.NVarChar,2000).Value=reply.Trim(); cmd.Parameters.Add("@ReviewId",SqlDbType.Int).Value=reviewId;
        cmd.Parameters.Add("@OwnerId",SqlDbType.Int).Value=ownerId; cmd.Parameters.Add("@IsAdmin",SqlDbType.Bit).Value=admin;
        if(await cmd.ExecuteNonQueryAsync()==0) throw new InvalidOperationException("Не удалось сохранить ответ: отзыв не найден или объект вам не принадлежит.");
    }

    public async Task<PropertyRating> GetPropertyRatingAsync(int propertyId)
    {
        const string sql="SELECT CAST(AVG(CAST(Rating AS DECIMAL(5,2))) AS DECIMAL(5,2)),COUNT(*) FROM dbo.Reviews WHERE PropertyId=@Id;";
        await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync(); await using var cmd=new SqlCommand(sql,cn); cmd.Parameters.Add("@Id",SqlDbType.Int).Value=propertyId;
        await using var rd=await cmd.ExecuteReaderAsync(); if(!await rd.ReadAsync()) return new PropertyRating();
        return new PropertyRating { Average=rd.IsDBNull(0)?0:rd.GetDecimal(0),Count=rd.GetInt32(1) };
    }

    public async Task<List<PropertyReview>> GetPropertyReviewsAsync(int propertyId)
    {
        const string sql=@"SELECT TOP(20) r.Rating,r.ReviewText,r.CreatedAt,u.FullName,r.OwnerReply
FROM dbo.Reviews r JOIN dbo.Users u ON u.UserId=r.TenantId WHERE r.PropertyId=@Id ORDER BY r.CreatedAt DESC;";
        var result=new List<PropertyReview>(); await using var cn=DbConnectionFactory.CreateConnection(); await cn.OpenAsync();
        await using var cmd=new SqlCommand(sql,cn); cmd.Parameters.Add("@Id",SqlDbType.Int).Value=propertyId; await using var rd=await cmd.ExecuteReaderAsync();
        while(await rd.ReadAsync()) result.Add(new PropertyReview { Rating=rd.GetByte(0),ReviewText=rd.IsDBNull(1)?"":rd.GetString(1),CreatedAt=rd.GetDateTime(2),TenantName=rd.GetString(3),OwnerReply=rd.IsDBNull(4)?null:rd.GetString(4) });
        return result;
    }
}
