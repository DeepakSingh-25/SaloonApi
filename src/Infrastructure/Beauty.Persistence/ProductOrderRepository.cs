using System.Data;
using System.Text.Json;
using Beauty.Domain;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record AdminProductOrder(string Reference, string CustomerName, string Mobile, string Email, string? Notes,
    decimal Total, string Status, string? InternalNotes, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc,
    IReadOnlyList<ProductOrderItem> Items);

public sealed class ProductOrderRepository(IConfiguration configuration)
{
    private const string Columns = """
        o."Reference", o."CustomerName", o."Mobile", o."Email", o."Notes", o."Total", o."Status", o."InternalNotes", o."CreatedAtUtc", o."UpdatedAtUtc",
        (SELECT COALESCE(json_agg(json_build_object(
            'ProductId', i."ProductId", 'ProductName', i."ProductName", 'Size', i."Size",
            'UnitPrice', i."UnitPrice", 'Quantity', i."Quantity") ORDER BY i."ProductName", i."ProductId"), '[]'::json)
         FROM dbo."ProductOrderItems" i WHERE i."OrderId" = o."Id")
        """;

    public async Task<string?> FindReferenceAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT \"Reference\" FROM dbo.\"ProductOrders\" WHERE \"Id\" = @Id", connection);
        command.Parameters.Add("@Id", NpgsqlDbType.Uuid).Value = id;
        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }

    /// <summary>Saves the order and its products together, or nothing at all.</summary>
    public async Task SaveAsync(ProductOrder order, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (NpgsqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            INSERT INTO dbo."ProductOrders" ("Id", "Reference", "CustomerName", "Mobile", "Email", "Notes", "Total", "CreatedAtUtc")
            VALUES (@Id, @Reference, @CustomerName, @Mobile, @Email, @Notes, @Total, @CreatedAtUtc)
            """, connection, transaction);
        command.Parameters.Add("@Id", NpgsqlDbType.Uuid).Value = order.Id;
        command.Parameters.Add("@Reference", NpgsqlDbType.Varchar, 32).Value = order.Reference;
        command.Parameters.Add("@CustomerName", NpgsqlDbType.Varchar, 100).Value = order.CustomerName;
        command.Parameters.Add("@Mobile", NpgsqlDbType.Varchar, 10).Value = order.Mobile;
        command.Parameters.Add("@Email", NpgsqlDbType.Varchar, 254).Value = order.Email;
        command.Parameters.Add("@Notes", NpgsqlDbType.Varchar, 1000).Value = (object?)order.Notes ?? DBNull.Value;
        AddMoney(command, "@Total", 14, order.Total);
        command.Parameters.Add("@CreatedAtUtc", NpgsqlDbType.Timestamp).Value = SaloonDatabase.Timestamp(order.CreatedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);

        foreach (var item in order.Items)
        {
            await using var insert = new NpgsqlCommand("""
                INSERT INTO dbo."ProductOrderItems" ("OrderId", "ProductId", "ProductName", "Size", "UnitPrice", "Quantity")
                VALUES (@OrderId, @ProductId, @ProductName, @Size, @UnitPrice, @Quantity)
                """, connection, transaction);
            insert.Parameters.Add("@OrderId", NpgsqlDbType.Uuid).Value = order.Id;
            insert.Parameters.Add("@ProductId", NpgsqlDbType.Varchar, 80).Value = item.ProductId;
            insert.Parameters.Add("@ProductName", NpgsqlDbType.Varchar, 120).Value = item.ProductName;
            insert.Parameters.Add("@Size", NpgsqlDbType.Varchar, 40).Value = item.Size;
            AddMoney(insert, "@UnitPrice", 10, item.UnitPrice);
            insert.Parameters.Add("@Quantity", NpgsqlDbType.Integer).Value = item.Quantity;
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<AdminProductOrder> Items, int Total)> ListAsync(int page, int pageSize, string search, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Search = '' OR strpos(lower(o."Reference"), lower(@Search)) > 0 OR strpos(lower(o."CustomerName"), lower(@Search)) > 0
             OR strpos(lower(o."Mobile"), lower(@Search)) > 0 OR strpos(lower(o."Email"), lower(@Search)) > 0 OR strpos(lower(o."Status"), lower(@Search)) > 0
             OR EXISTS (SELECT 1 FROM dbo."ProductOrderItems" s WHERE s."OrderId" = o."Id" AND strpos(lower(s."ProductName"), lower(@Search)) > 0))
            """;
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var count = new NpgsqlCommand($"SELECT COUNT(*)::integer FROM dbo.\"ProductOrders\" o WHERE {filter}", connection);
        count.Parameters.Add("@Search", NpgsqlDbType.Varchar, 100).Value = search;
        var total = (int)(await count.ExecuteScalarAsync(cancellationToken) ?? 0);
        await using var command = new NpgsqlCommand($"""
            SELECT {Columns} FROM dbo."ProductOrders" o WHERE {filter}
            ORDER BY o."CreatedAtUtc" DESC, o."Id" DESC LIMIT @PageSize OFFSET @Offset
            """, connection);
        command.Parameters.Add("@Search", NpgsqlDbType.Varchar, 100).Value = search;
        command.Parameters.Add("@Offset", NpgsqlDbType.Integer).Value = (page - 1) * pageSize;
        command.Parameters.Add("@PageSize", NpgsqlDbType.Integer).Value = pageSize;
        var items = new List<AdminProductOrder>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return (items, total);
    }

    public async Task<AdminProductOrder?> UpdateAsync(string reference, string status, string? notes, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand($"""
            UPDATE dbo."ProductOrders" SET "Status" = @Status, "InternalNotes" = @Notes, "UpdatedAtUtc" = (clock_timestamp() AT TIME ZONE 'UTC')
            WHERE "Reference" = @Reference;
            SELECT {Columns} FROM dbo."ProductOrders" o WHERE o."Reference" = @Reference;
            """, connection);
        command.Parameters.Add("@Reference", NpgsqlDbType.Varchar, 32).Value = reference;
        command.Parameters.Add("@Status", NpgsqlDbType.Varchar, 20).Value = status;
        command.Parameters.Add("@Notes", NpgsqlDbType.Varchar, 1000).Value = (object?)notes ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    private static void AddMoney(NpgsqlCommand command, string name, byte precision, decimal value)
    {
        var parameter = command.Parameters.Add(name, NpgsqlDbType.Numeric);
        parameter.Precision = precision;
        parameter.Scale = 2;
        parameter.Value = value;
    }

    private static AdminProductOrder Read(NpgsqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
        reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetDecimal(5), reader.GetString(6),
        reader.IsDBNull(7) ? null : reader.GetString(7), SaloonDatabase.Utc(reader.GetDateTime(8)),
        reader.IsDBNull(9) ? null : SaloonDatabase.Utc(reader.GetDateTime(9)),
        reader.IsDBNull(10) ? [] : JsonSerializer.Deserialize<List<ProductOrderItem>>(reader.GetString(10))!);

}
