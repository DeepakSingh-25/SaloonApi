using System.Data;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record BeautyOffer(string Id, string Title, string Eyebrow, string Description,
    string ImageKey, DateOnly? StartsOn, DateOnly? EndsOn, bool IsActive, int SortOrder, DateTime UpdatedAtUtc);

public sealed class BeautyOfferRepository(IConfiguration configuration)
{
    private NpgsqlConnection CreateConnection() => SaloonDatabase.Create(configuration);

    public async Task<IReadOnlyList<BeautyOffer>> ListAsync(bool includeHidden, DateOnly today, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            SELECT "Id", "Title", "Eyebrow", "Description", "ImageKey", "StartsOn", "EndsOn", "IsActive", "SortOrder", "UpdatedAtUtc"
            FROM dbo."BeautyOffers"
            WHERE @IncludeHidden = TRUE OR ("IsActive" = TRUE AND ("StartsOn" IS NULL OR "StartsOn" <= @Today)
                AND ("EndsOn" IS NULL OR "EndsOn" >= @Today))
            ORDER BY "SortOrder", "Id"
            """, connection);
        command.Parameters.Add("@IncludeHidden", NpgsqlDbType.Boolean).Value = includeHidden;
        command.Parameters.Add("@Today", NpgsqlDbType.Date).Value = today.ToDateTime(TimeOnly.MinValue);
        var items = new List<BeautyOffer>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return items;
    }

    public async Task<BeautyOffer> CreateAsync(BeautyOffer offer, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            INSERT INTO dbo."BeautyOffers" ("Id", "Title", "Eyebrow", "Description", "ImageKey", "StartsOn", "EndsOn", "IsActive", "SortOrder")
            VALUES (@Id, @Title, @Eyebrow, @Description, @ImageKey, @StartsOn, @EndsOn, @IsActive, @SortOrder)
            RETURNING "Id", "Title", "Eyebrow", "Description", "ImageKey",
                   "StartsOn", "EndsOn", "IsActive", "SortOrder", "UpdatedAtUtc"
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
        await using var command = new NpgsqlCommand("""
            UPDATE dbo."BeautyOffers" SET "Title" = @Title, "Eyebrow" = @Eyebrow, "Description" = @Description,
                "ImageKey" = @ImageKey, "StartsOn" = @StartsOn, "EndsOn" = @EndsOn, "IsActive" = @IsActive,
                "SortOrder" = @SortOrder, "UpdatedAtUtc" = (clock_timestamp() AT TIME ZONE 'UTC')
            WHERE "Id" = @Id
            RETURNING "Id", "Title", "Eyebrow", "Description", "ImageKey",
                   "StartsOn", "EndsOn", "IsActive", "SortOrder", "UpdatedAtUtc"
            """, connection);
        Bind(command, offer);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("DELETE FROM dbo.\"BeautyOffers\" WHERE \"Id\" = @Id", connection);
        command.Parameters.Add("@Id", NpgsqlDbType.Varchar, 80).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void Bind(NpgsqlCommand command, BeautyOffer offer)
    {
        command.Parameters.Add("@Id", NpgsqlDbType.Varchar, 80).Value = offer.Id;
        command.Parameters.Add("@Title", NpgsqlDbType.Varchar, 120).Value = offer.Title;
        command.Parameters.Add("@Eyebrow", NpgsqlDbType.Varchar, 80).Value = offer.Eyebrow;
        command.Parameters.Add("@Description", NpgsqlDbType.Varchar, 500).Value = offer.Description;
        command.Parameters.Add("@ImageKey", NpgsqlDbType.Varchar, 40).Value = offer.ImageKey;
        command.Parameters.Add("@StartsOn", NpgsqlDbType.Date).Value = offer.StartsOn?.ToDateTime(TimeOnly.MinValue) ?? (object)DBNull.Value;
        command.Parameters.Add("@EndsOn", NpgsqlDbType.Date).Value = offer.EndsOn?.ToDateTime(TimeOnly.MinValue) ?? (object)DBNull.Value;
        command.Parameters.Add("@IsActive", NpgsqlDbType.Boolean).Value = offer.IsActive;
        command.Parameters.Add("@SortOrder", NpgsqlDbType.Integer).Value = offer.SortOrder;
    }

    private static BeautyOffer Read(NpgsqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
        reader.GetString(4), reader.IsDBNull(5) ? null : reader.GetFieldValue<DateOnly>(5),
        reader.IsDBNull(6) ? null : reader.GetFieldValue<DateOnly>(6),
        reader.GetBoolean(7), reader.GetInt32(8), SaloonDatabase.Utc(reader.GetDateTime(9)));
}
