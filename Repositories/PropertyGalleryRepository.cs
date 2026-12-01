using Microsoft.Data.SqlClient;
using RentHome.Data;
using RentHome.Models;
using System.Data;

namespace RentHome.Repositories;

public sealed class PropertyGalleryRepository
{
    public async Task<IReadOnlyList<PropertyPhoto>> GetPhotosAsync(int propertyId, CancellationToken ct = default)
    {
        const string sql = @"SELECT PhotoId, PropertyId, PhotoPath, SortOrder, CreatedAt
FROM dbo.PropertyPhotos WHERE PropertyId=@PropertyId ORDER BY SortOrder, PhotoId;";
        var result = new List<PropertyPhoto>();
        await using var cn = DbConnectionFactory.CreateConnection();
        await cn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
        await using var rd = await cmd.ExecuteReaderAsync(ct);
        while (await rd.ReadAsync(ct)) result.Add(new PropertyPhoto
        {
            PhotoId = rd.GetInt32(0), PropertyId = rd.GetInt32(1), PhotoPath = rd.GetString(2),
            SortOrder = rd.GetInt32(3), CreatedAt = rd.GetDateTime(4)
        });
        return result;
    }

    public async Task AddPhotoAsync(int propertyId, int ownerId, string path, CancellationToken ct = default)
    {
        const string sql = @"INSERT dbo.PropertyPhotos(PropertyId, PhotoPath, SortOrder)
SELECT @PropertyId, @Path, COALESCE((SELECT MAX(SortOrder)+1 FROM dbo.PropertyPhotos WHERE PropertyId=@PropertyId),0)
WHERE EXISTS(SELECT 1 FROM dbo.Properties WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId)
  AND (SELECT COUNT(*) FROM dbo.PropertyPhotos WHERE PropertyId=@PropertyId) < 20;";
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync(ct);
        await using var cmd = new SqlCommand(sql, cn);
        cmd.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
        cmd.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
        cmd.Parameters.Add("@Path", SqlDbType.NVarChar, 1000).Value = path;
        if (await cmd.ExecuteNonQueryAsync(ct) != 1) throw new InvalidOperationException("Фото не добавлено: проверьте права владельца и лимит в 20 фотографий на объявление.");
    }

    public async Task DeletePhotoAsync(int photoId, int propertyId, int ownerId, CancellationToken ct = default)
    {
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync(ct);
        await using var tx = await cn.BeginTransactionAsync(ct);
        string? deletedPath;
        await using (var find = new SqlCommand(@"SELECT ph.PhotoPath FROM dbo.PropertyPhotos ph
INNER JOIN dbo.Properties p ON p.PropertyId=ph.PropertyId
WHERE ph.PhotoId=@PhotoId AND ph.PropertyId=@PropertyId AND p.OwnerId=@OwnerId;", cn, (SqlTransaction)tx))
        {
            find.Parameters.Add("@PhotoId", SqlDbType.Int).Value = photoId;
            find.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            find.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            deletedPath = await find.ExecuteScalarAsync(ct) as string;
        }
        if (deletedPath == null) throw new UnauthorizedAccessException("Не удалось удалить фото: проверьте права владельца.");
        await using (var del = new SqlCommand("DELETE FROM dbo.PropertyPhotos WHERE PhotoId=@PhotoId;", cn, (SqlTransaction)tx))
        { del.Parameters.Add("@PhotoId", SqlDbType.Int).Value = photoId; await del.ExecuteNonQueryAsync(ct); }
        await using (var normalize = new SqlCommand(@";WITH ordered AS (
 SELECT PhotoId, ROW_NUMBER() OVER(ORDER BY SortOrder, PhotoId)-1 AS NewOrder
 FROM dbo.PropertyPhotos WHERE PropertyId=@PropertyId)
 UPDATE ph SET SortOrder=o.NewOrder FROM dbo.PropertyPhotos ph INNER JOIN ordered o ON o.PhotoId=ph.PhotoId;
 UPDATE dbo.Properties SET MainPhotoPath=(SELECT TOP(1) PhotoPath FROM dbo.PropertyPhotos WHERE PropertyId=@PropertyId ORDER BY SortOrder, PhotoId)
 WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId;", cn, (SqlTransaction)tx))
        {
            normalize.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            normalize.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            await normalize.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
        // The image file is deliberately retained so a shared/local path is never removed accidentally.
    }

    public async Task SetMainPhotoAsync(int propertyId, int ownerId, string path, CancellationToken ct = default)
    {
        await using var cn = DbConnectionFactory.CreateConnection(); await cn.OpenAsync(ct);
        await using var tx = await cn.BeginTransactionAsync(ct);
        await using (var verify = new SqlCommand("SELECT COUNT(1) FROM dbo.Properties WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId;", cn, (SqlTransaction)tx))
        {
            verify.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            verify.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            if (Convert.ToInt32(await verify.ExecuteScalarAsync(ct)) != 1) throw new UnauthorizedAccessException("Не удалось назначить главное фото.");
        }
        await using (var shift = new SqlCommand("UPDATE dbo.PropertyPhotos SET SortOrder=SortOrder+1 WHERE PropertyId=@PropertyId; UPDATE dbo.PropertyPhotos SET SortOrder=0 WHERE PropertyId=@PropertyId AND PhotoPath=@Path; UPDATE dbo.Properties SET MainPhotoPath=@Path WHERE PropertyId=@PropertyId AND OwnerId=@OwnerId;", cn, (SqlTransaction)tx))
        {
            shift.Parameters.Add("@Path", SqlDbType.NVarChar, 1000).Value = path;
            shift.Parameters.Add("@PropertyId", SqlDbType.Int).Value = propertyId;
            shift.Parameters.Add("@OwnerId", SqlDbType.Int).Value = ownerId;
            await shift.ExecuteNonQueryAsync(ct);
        }
        await tx.CommitAsync(ct);
    }
}
