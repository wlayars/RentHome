using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

/// <summary>Финансовые показатели владельца. Доходом считаются только оплаченные и завершённые бронирования.</summary>
public sealed class FinanceRepository
{
    public async Task<FinanceDashboardData> GetDashboardAsync(int ownerId, int months)
    {
        if (ownerId <= 0) throw new ArgumentOutOfRangeException(nameof(ownerId));
        if (months is not (3 or 6 or 12)) months = 12;

        DateTime currentMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime startDate = currentMonth.AddMonths(-(months - 1));
        var monthly = new List<FinanceMonthPoint>();
        var transactions = new List<FinanceTransaction>();
        decimal revenue = 0m, average = 0m, awaitingAmount = 0m;
        int paidCount = 0, awaitingCount = 0;

        await using var connection = DbConnectionFactory.CreateConnection();
        await connection.OpenAsync();

        const string summarySql = @"
SELECT
    COALESCE(SUM(CASE WHEN b.Status IN (N'Paid',N'Completed') THEN b.TotalPrice-b.ServiceFee ELSE 0 END),0) AS Revenue,
    SUM(CASE WHEN b.Status IN (N'Paid',N'Completed') THEN 1 ELSE 0 END) AS PaidCount,
    COALESCE(AVG(CASE WHEN b.Status IN (N'Paid',N'Completed') THEN b.TotalPrice-b.ServiceFee END),0) AS AverageBooking,
    SUM(CASE WHEN b.Status=N'Confirmed' THEN 1 ELSE 0 END) AS AwaitingCount,
    COALESCE(SUM(CASE WHEN b.Status=N'Confirmed' THEN b.TotalPrice-b.ServiceFee ELSE 0 END),0) AS AwaitingAmount
FROM dbo.Bookings b
INNER JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
WHERE p.OwnerId=@OwnerId
  AND b.CreatedAt >= @StartDate
  AND b.CreatedAt < DATEADD(MONTH,1,@CurrentMonth)
  AND b.Status IN (N'Pending',N'Confirmed',N'Paid',N'Completed',N'Cancelled',N'Rejected');";
        await using (var command = new SqlCommand(summarySql, connection))
        {
            command.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate;
            command.Parameters.Add("@CurrentMonth", SqlDbType.Date).Value = currentMonth;
            await using var reader = await command.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                revenue = reader.GetDecimal(0);
                paidCount = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
                average = reader.GetDecimal(2);
                awaitingCount = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
                awaitingAmount = reader.GetDecimal(4);
            }
        }

        const string monthlySql = @"
;WITH Months AS
(
    SELECT @StartDate AS MonthStart
    UNION ALL
    SELECT DATEADD(MONTH,1,MonthStart)
    FROM Months
    WHERE MonthStart < @CurrentMonth
), PaidByMonth AS
(
    SELECT DATEFROMPARTS(YEAR(b.CreatedAt),MONTH(b.CreatedAt),1) AS MonthStart,
           SUM(b.TotalPrice-b.ServiceFee) AS Revenue
    FROM dbo.Bookings b
    INNER JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
    WHERE p.OwnerId=@OwnerId
      AND b.Status IN (N'Paid',N'Completed')
      AND b.CreatedAt >= @StartDate
      AND b.CreatedAt < DATEADD(MONTH,1,@CurrentMonth)
    GROUP BY DATEFROMPARTS(YEAR(b.CreatedAt),MONTH(b.CreatedAt),1)
)
SELECT m.MonthStart,COALESCE(p.Revenue,0)
FROM Months m LEFT JOIN PaidByMonth p ON p.MonthStart=m.MonthStart
ORDER BY m.MonthStart
OPTION (MAXRECURSION 12);";
        await using (var command = new SqlCommand(monthlySql, connection))
        {
            command.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate;
            command.Parameters.Add("@CurrentMonth", SqlDbType.Date).Value = currentMonth;
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync()) monthly.Add(new FinanceMonthPoint(reader.GetDateTime(0), reader.GetDecimal(1)));
        }

        const string transactionsSql = @"
SELECT TOP (100) b.BookingId,p.Title,u.FullName,b.CheckIn,b.CheckOut,b.CreatedAt,
       b.TotalPrice,b.ServiceFee,b.TotalPrice-b.ServiceFee,b.Status
FROM dbo.Bookings b
INNER JOIN dbo.Properties p ON p.PropertyId=b.PropertyId
INNER JOIN dbo.Users u ON u.UserId=b.TenantId
WHERE p.OwnerId=@OwnerId
  AND b.CreatedAt >= @StartDate
  AND b.CreatedAt < DATEADD(MONTH,1,@CurrentMonth)
ORDER BY b.CreatedAt DESC,b.BookingId DESC;";
        await using (var command = new SqlCommand(transactionsSql, connection))
        {
            command.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            command.Parameters.Add("@StartDate", SqlDbType.Date).Value = startDate;
            command.Parameters.Add("@CurrentMonth", SqlDbType.Date).Value = currentMonth;
            await using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                transactions.Add(new FinanceTransaction(
                    reader.GetInt32(0), reader.GetString(1), reader.GetString(2),
                    reader.GetDateTime(3), reader.GetDateTime(4), reader.GetDateTime(5),
                    reader.GetDecimal(6), reader.GetDecimal(7), reader.GetDecimal(8), reader.GetString(9)));
            }
        }

        return new FinanceDashboardData
        {
            Revenue = revenue,
            PaidBookings = paidCount,
            AverageBooking = average,
            AwaitingPaymentBookings = awaitingCount,
            AwaitingPaymentAmount = awaitingAmount,
            MonthlyRevenue = monthly,
            Transactions = transactions
        };
    }
}
