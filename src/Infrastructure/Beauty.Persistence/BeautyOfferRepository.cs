using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record BeautyOffer(string Id, string Title, string Eyebrow, string Description,
    string ImageKey, DateOnly? StartsOn, DateOnly? EndsOn, bool IsActive, int SortOrder, DateTime UpdatedAtUtc);

public sealed class BeautyOfferRepository(IConfiguration configuration)
{
    private SqlConnection CreateConnection() => SaloonDatabase.Create(configuration);

    public async Task<IReadOnlyList<BeautyOffer>> ListAsync(bool includeHidden, DateOnly today, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("""
            SELECT Id, Title, Eyebrow, Description, ImageKey, StartsOn, EndsOn, IsActive, SortOrder, UpdatedAtUtc
            FROM dbo.BeautyOffers
            WHERE @IncludeHidden = 1 OR (IsActive = 1 AND (StartsOn IS NULL OR StartsOn <= @Today)
                AND (EndsOn IS NULL OR EndsOn >= @Today))
            ORDER BY SortOrder, Id
            """, connection);
        command.Parameters.Add("@IncludeHidden", SqlDbType.Bit).Value = includeHidden;
        command.Parameters.Add("@Today", SqlDbType.Date).Value = today.ToDateTime(TimeOnly.MinValue);
        var items = new List<BeautyOffer>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return items;
    }

    public async Task<BeautyOffer> CreateAsync(BeautyOffer offer, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("""
            INSERT dbo.BeautyOffers (Id, Title, Eyebrow, Description, ImageKey, StartsOn, EndsOn, IsActive, SortOrder)
            OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Eyebrow, INSERTED.Description, INSERTED.ImageKey,
                   INSERTED.StartsOn, INSERTED.EndsOn, INSERTED.IsActive, INSERTED.SortOrder, INSERTED.UpdatedAtUtc
            VALUES (@Id, @Title, @Eyebrow, @Description, @ImageKey, @StartsOn, @EndsOn, @IsActive, @SortOrder)
            """, connection);
        Bind(command, offer);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return Read(reader);
    }

    public async Task<BeautyOffer?> UpdateAsync(BeautyOffer offer, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("""
            UPDATE dbo.BeautyOffers SET Title = @Title, Eyebrow = @Eyebrow, Description = @Description,
                ImageKey = @ImageKey, StartsOn = @StartsOn, EndsOn = @EndsOn, IsActive = @IsActive,
                SortOrder = @SortOrder, UpdatedAtUtc = SYSUTCDATETIME()
            OUTPUT INSERTED.Id, INSERTED.Title, INSERTED.Eyebrow, INSERTED.Description, INSERTED.ImageKey,
                   INSERTED.StartsOn, INSERTED.EndsOn, INSERTED.IsActive, INSERTED.SortOrder, INSERTED.UpdatedAtUtc
            WHERE Id = @Id
            """, connection);
        Bind(command, offer);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("DELETE dbo.BeautyOffers WHERE Id = @Id", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void Bind(SqlCommand command, BeautyOffer offer)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = offer.Id;
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 120).Value = offer.Title;
        command.Parameters.Add("@Eyebrow", SqlDbType.NVarChar, 80).Value = offer.Eyebrow;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = offer.Description;
        command.Parameters.Add("@ImageKey", SqlDbType.VarChar, 40).Value = offer.ImageKey;
        command.Parameters.Add("@StartsOn", SqlDbType.Date).Value = offer.StartsOn?.ToDateTime(TimeOnly.MinValue) ?? (object)DBNull.Value;
        command.Parameters.Add("@EndsOn", SqlDbType.Date).Value = offer.EndsOn?.ToDateTime(TimeOnly.MinValue) ?? (object)DBNull.Value;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = offer.IsActive;
        command.Parameters.Add("@SortOrder", SqlDbType.Int).Value = offer.SortOrder;
    }

    private static BeautyOffer Read(SqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
        reader.GetString(4), reader.IsDBNull(5) ? null : DateOnly.FromDateTime(reader.GetDateTime(5)),
        reader.IsDBNull(6) ? null : DateOnly.FromDateTime(reader.GetDateTime(6)),
        reader.GetBoolean(7), reader.GetInt32(8), reader.GetDateTime(9));
}
