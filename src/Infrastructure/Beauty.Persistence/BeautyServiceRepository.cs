using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record BeautyServiceSetting(string Id, string Name, decimal Price, int DurationMinutes,
    bool IsAvailable, string Group, string Category, string ImageKey, string ImageAlt, string Description,
    string Detail, IReadOnlyList<string> Benefits, IReadOnlyList<string> Steps, bool IsFeatured,
    int SortOrder, DateTime UpdatedAtUtc);

public sealed class BeautyServiceRepository(IConfiguration configuration)
{
    private const string Columns = "Id, Name, Price, DurationMinutes, IsAvailable, GroupName, Category, ImageKey, ImageAlt, Description, Detail, Benefits, Steps, IsFeatured, SortOrder, UpdatedAtUtc";

    private SqlConnection CreateConnection() => SaloonDatabase.Create(configuration);

    public async Task<IReadOnlyList<BeautyServiceSetting>> ListAsync(bool includeUnavailable, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand($"""
            SELECT {Columns}
            FROM dbo.BeautyServices
            WHERE @IncludeUnavailable = 1 OR IsAvailable = 1
            ORDER BY SortOrder, Id
            """, connection);
        command.Parameters.Add("@IncludeUnavailable", SqlDbType.Bit).Value = includeUnavailable;
        var items = new List<BeautyServiceSetting>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return items;
    }

    public async Task<bool> IsAvailableAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.BeautyServices WHERE Id = @Id AND IsAvailable = 1", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = id;
        return (int)(await command.ExecuteScalarAsync(cancellationToken) ?? 0) == 1;
    }

    public async Task CreateAsync(BeautyServiceSetting item, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("""
            INSERT dbo.BeautyServices (Id, Name, Price, DurationMinutes, IsAvailable, GroupName, Category, ImageKey,
                ImageAlt, Description, Detail, Benefits, Steps, IsFeatured, SortOrder)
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
        await using var command = new SqlCommand("""
            UPDATE dbo.BeautyServices
            SET Name = @Name, Price = @Price, DurationMinutes = @Duration, IsAvailable = @IsAvailable,
                GroupName = @Group, Category = @Category, ImageKey = @ImageKey, ImageAlt = @ImageAlt,
                Description = @Description, Detail = @Detail, Benefits = @Benefits, Steps = @Steps,
                IsFeatured = @IsFeatured, SortOrder = @SortOrder, UpdatedAtUtc = SYSUTCDATETIME()
            WHERE Id = @Id
            """, connection);
        Bind(command, item);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> DeleteAsync(string id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("DELETE dbo.BeautyServices WHERE Id = @Id", connection);
        command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = id;
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    private static void Bind(SqlCommand command, BeautyServiceSetting item)
    {
        command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = item.Id;
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = item.Name;
        var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = item.Price;
        command.Parameters.Add("@Duration", SqlDbType.SmallInt).Value = item.DurationMinutes;
        command.Parameters.Add("@IsAvailable", SqlDbType.Bit).Value = item.IsAvailable;
        command.Parameters.Add("@Group", SqlDbType.NVarChar, 40).Value = item.Group;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 80).Value = item.Category;
        command.Parameters.Add("@ImageKey", SqlDbType.VarChar, 40).Value = item.ImageKey;
        command.Parameters.Add("@ImageAlt", SqlDbType.NVarChar, 200).Value = item.ImageAlt;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        command.Parameters.Add("@Detail", SqlDbType.NVarChar, 2000).Value = item.Detail;
        command.Parameters.Add("@Benefits", SqlDbType.NVarChar, 2000).Value = string.Join('\n', item.Benefits);
        command.Parameters.Add("@Steps", SqlDbType.NVarChar, 2000).Value = string.Join('\n', item.Steps);
        command.Parameters.Add("@IsFeatured", SqlDbType.Bit).Value = item.IsFeatured;
        command.Parameters.Add("@SortOrder", SqlDbType.Int).Value = item.SortOrder;
    }

    private static BeautyServiceSetting Read(SqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetDecimal(2), reader.GetInt16(3), reader.GetBoolean(4),
        reader.GetString(5), reader.GetString(6), reader.GetString(7), reader.GetString(8), reader.GetString(9),
        reader.GetString(10), Lines(reader.GetString(11)), Lines(reader.GetString(12)),
        reader.GetBoolean(13), reader.GetInt32(14), reader.GetDateTime(15));

    private static string[] Lines(string text) =>
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
