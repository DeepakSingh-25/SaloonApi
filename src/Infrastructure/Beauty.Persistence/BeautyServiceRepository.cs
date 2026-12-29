using System.Data;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record BeautyServiceSetting(string Id, string Name, decimal Price, int DurationMinutes,
    bool IsAvailable, string Group, string Category, string ImageKey, string ImageAlt, string Description,
    string Detail, IReadOnlyList<string> Benefits, IReadOnlyList<string> Steps, bool IsFeatured,
    int SortOrder, DateTime UpdatedAtUtc);

public sealed class BeautyServiceRepository(IConfiguration configuration)
{
    private const string Columns = "\"Id\", \"Name\", \"Price\", \"DurationMinutes\", \"IsAvailable\", \"GroupName\", \"Category\", \"ImageKey\", \"ImageAlt\", \"Description\", \"Detail\", \"Benefits\", \"Steps\", \"IsFeatured\", \"SortOrder\", \"UpdatedAtUtc\"";

    private NpgsqlConnection CreateConnection() => SaloonDatabase.Create(configuration);

    public async Task<IReadOnlyList<BeautyServiceSetting>> ListAsync(bool includeUnavailable, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"""
            SELECT {Columns}
            FROM dbo."BeautyServices"
            WHERE @IncludeUnavailable = TRUE OR "IsAvailable" = TRUE
            ORDER BY "SortOrder", "Id"
            """, connection);
        command.Parameters.Add("@IncludeUnavailable", NpgsqlDbType.Boolean).Value = includeUnavailable;
        var items = new List<BeautyServiceSetting>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return items;
    }

    public async Task<bool> IsAvailableAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT COUNT(*)::integer FROM dbo.\"BeautyServices\" WHERE \"Id\" = @Id AND \"IsAvailable\" = TRUE", connection);
        command.Parameters.Add("@Id", NpgsqlDbType.Varchar, 80).Value = id;
        return (int)(await command.ExecuteScalarAsync(cancellationToken) ?? 0) == 1;
    }

    public async Task CreateAsync(BeautyServiceSetting item, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            INSERT INTO dbo."BeautyServices" ("Id", "Name", "Price", "DurationMinutes", "IsAvailable", "GroupName", "Category", "ImageKey",
                "ImageAlt", "Description", "Detail", "Benefits", "Steps", "IsFeatured", "SortOrder")
            VALUES (@Id, @Name, @Price, @Duration, @IsAvailable, @Group, @Category, @ImageKey,
                @ImageAlt, @Description, @Detail, @Benefits, @Steps, @IsFeatured, @SortOrder)
            """, connection);
        Bind(command, item);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(BeautyServiceSetting item, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            UPDATE dbo."BeautyServices"
            SET "Name" = @Name, "Price" = @Price, "DurationMinutes" = @Duration, "IsAvailable" = @IsAvailable,
                "GroupName" = @Group, "Category" = @Category, "ImageKey" = @ImageKey, "ImageAlt" = @ImageAlt,
                "Description" = @Description, "Detail" = @Detail, "Benefits" = @Benefits, "Steps" = @Steps,
                "IsFeatured" = @IsFeatured, "SortOrder" = @SortOrder, "UpdatedAtUtc" = (clock_timestamp() AT TIME ZONE 'UTC')
            WHERE "Id" = @Id
            """, connection);
        Bind(command, item);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("DELETE FROM dbo.\"BeautyServices\" WHERE \"Id\" = @Id", connection);
        command.Parameters.Add("@Id", NpgsqlDbType.Varchar, 80).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void Bind(NpgsqlCommand command, BeautyServiceSetting item)
    {
        command.Parameters.Add("@Id", NpgsqlDbType.Varchar, 80).Value = item.Id;
        command.Parameters.Add("@Name", NpgsqlDbType.Varchar, 120).Value = item.Name;
        var price = command.Parameters.Add("@Price", NpgsqlDbType.Numeric);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = item.Price;
        command.Parameters.Add("@Duration", NpgsqlDbType.Smallint).Value = checked((short)item.DurationMinutes);
        command.Parameters.Add("@IsAvailable", NpgsqlDbType.Boolean).Value = item.IsAvailable;
        command.Parameters.Add("@Group", NpgsqlDbType.Varchar, 40).Value = item.Group;
        command.Parameters.Add("@Category", NpgsqlDbType.Varchar, 80).Value = item.Category;
        command.Parameters.Add("@ImageKey", NpgsqlDbType.Varchar, 40).Value = item.ImageKey;
        command.Parameters.Add("@ImageAlt", NpgsqlDbType.Varchar, 200).Value = item.ImageAlt;
        command.Parameters.Add("@Description", NpgsqlDbType.Varchar, 500).Value = item.Description;
        command.Parameters.Add("@Detail", NpgsqlDbType.Varchar, 2000).Value = item.Detail;
        command.Parameters.Add("@Benefits", NpgsqlDbType.Varchar, 2000).Value = string.Join('\n', item.Benefits);
        command.Parameters.Add("@Steps", NpgsqlDbType.Varchar, 2000).Value = string.Join('\n', item.Steps);
        command.Parameters.Add("@IsFeatured", NpgsqlDbType.Boolean).Value = item.IsFeatured;
        command.Parameters.Add("@SortOrder", NpgsqlDbType.Integer).Value = item.SortOrder;
    }

    private static BeautyServiceSetting Read(NpgsqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), reader.GetInt16(3), reader.GetBoolean(4),
        reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8), reader.GetString(9),
        reader.GetString(10), Lines(reader.GetString(11)), Lines(reader.GetString(12)),
        reader.GetBoolean(13), reader.GetInt32(14), SaloonDatabase.Utc(reader.GetDateTime(15)));

    private static string[] Lines(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
