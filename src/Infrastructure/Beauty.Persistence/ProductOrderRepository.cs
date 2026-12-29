using System.Data;
using System.Text.Json;
using Beauty.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record AdminProductOrder(string Reference, string CustomerName, string Mobile, string Email, string? Notes,
    decimal Total, string Status, string? InternalNotes, DateTime CreatedAtUtc, DateTime? UpdatedAtUtc,
    IReadOnlyList<ProductOrderItem> Items);

public sealed class ProductOrderRepository(IConfiguration configuration)
{
    private const string Columns = """
        o.Reference, o.CustomerName, o.Mobile, o.Email, o.Notes, o.Total, o.Status, o.InternalNotes, o.CreatedAtUtc, o.UpdatedAtUtc,
        (SELECT i.ProductId, i.ProductName, i.Size, i.UnitPrice, i.Quantity FROM dbo.ProductOrderItems i
         WHERE i.OrderId = o.Id ORDER BY i.ProductName, i.ProductId FOR JSON PATH)
        """;

    public async Task<string?> FindReferenceAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("SELECT Reference FROM dbo.ProductOrders WHERE Id = @Id", connection);
        command.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = id;
        return (string?)await command.ExecuteScalarAsync(cancellationToken);
    }

    /// <summary>Saves the order and its products together, or nothing at all.</summary>
    public async Task SaveAsync(ProductOrder order, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new SqlCommand("""
            INSERT dbo.ProductOrders (Id, Reference, CustomerName, Mobile, Email, Notes, Total, CreatedAtUtc)
            VALUES (@Id, @Reference, @CustomerName, @Mobile, @Email, @Notes, @Total, @CreatedAtUtc)
            """, connection, transaction);
        command.Parameters.Add("@Id", SqlDbType.UniqueIdentifier).Value = order.Id;
        command.Parameters.Add("@Reference", SqlDbType.VarChar, 32).Value = order.Reference;
        command.Parameters.Add("@CustomerName", SqlDbType.NVarChar, 100).Value = order.CustomerName;
        command.Parameters.Add("@Mobile", SqlDbType.VarChar, 10).Value = order.Mobile;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = order.Email;
        command.Parameters.Add("@Notes", SqlDbType.NVarChar, 1000).Value = (object?)order.Notes ?? DBNull.Value;
        AddMoney(command, "@Total", 14, order.Total);
        command.Parameters.Add("@CreatedAtUtc", SqlDbType.DateTime2).Value = order.CreatedAtUtc;
        await command.ExecuteNonQueryAsync(cancellationToken);

        foreach (var item in order.Items)
        {
            await using var insert = new SqlCommand("""
                INSERT dbo.ProductOrderItems (OrderId, ProductId, ProductName, Size, UnitPrice, Quantity)
                VALUES (@OrderId, @ProductId, @ProductName, @Size, @UnitPrice, @Quantity)
                """, connection, transaction);
            insert.Parameters.Add("@OrderId", SqlDbType.UniqueIdentifier).Value = order.Id;
            insert.Parameters.Add("@ProductId", SqlDbType.VarChar, 80).Value = item.ProductId;
            insert.Parameters.Add("@ProductName", SqlDbType.NVarChar, 120).Value = item.ProductName;
            insert.Parameters.Add("@Size", SqlDbType.NVarChar, 40).Value = item.Size;
            AddMoney(insert, "@UnitPrice", 10, item.UnitPrice);
            insert.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<AdminProductOrder> Items, int Total)> ListAsync(int page, int pageSize, string search, CancellationToken cancellationToken)
    {
        const string filter = """
            (@Search = N'' OR CHARINDEX(@Search, o.Reference) > 0 OR CHARINDEX(@Search, o.CustomerName) > 0
             OR CHARINDEX(@Search, o.Mobile) > 0 OR CHARINDEX(@Search, o.Email) > 0 OR CHARINDEX(@Search, o.Status) > 0
             OR EXISTS (SELECT 1 FROM dbo.ProductOrderItems s WHERE s.OrderId = o.Id AND CHARINDEX(@Search, s.ProductName) > 0))
            """;
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var count = new SqlCommand($"SELECT COUNT(*) FROM dbo.ProductOrders o WHERE {filter}", connection);
        count.Parameters.Add("@Search", SqlDbType.NVarChar, 100).Value = search;
        var total = (int)(await count.ExecuteScalarAsync(cancellationToken) ?? 0);
        await using var command = new SqlCommand($"""
            SELECT {Columns} FROM dbo.ProductOrders o WHERE {filter}
            ORDER BY o.CreatedAtUtc DESC, o.Id DESC OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY
            """, connection);
        command.Parameters.Add("@Search", SqlDbType.NVarChar, 100).Value = search;
        command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * pageSize;
        command.Parameters.Add("@PageSize", SqlDbType.Int).Value = pageSize;
        var items = new List<AdminProductOrder>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(Read(reader));
        return (items, total);
    }

    public async Task<AdminProductOrder?> UpdateAsync(string reference, string status, string? notes, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand($"""
            UPDATE dbo.ProductOrders SET Status = @Status, InternalNotes = @Notes, UpdatedAtUtc = SYSUTCDATETIME()
            WHERE Reference = @Reference;
            SELECT {Columns} FROM dbo.ProductOrders o WHERE o.Reference = @Reference;
            """, connection);
        command.Parameters.Add("@Reference", SqlDbType.VarChar, 32).Value = reference;
        command.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = status;
        command.Parameters.Add("@Notes", SqlDbType.NVarChar, 1000).Value = (object?)notes ?? DBNull.Value;
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Read(reader) : null;
    }

    private static void AddMoney(SqlCommand command, string name, byte precision, decimal value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = precision;
        parameter.Scale = 2;
        parameter.Value = value;
    }

    private static AdminProductOrder Read(SqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
        reader.IsDBNull(4) ? null : reader.GetString(4), reader.GetDecimal(5), reader.GetString(6),
        reader.IsDBNull(7) ? null : reader.GetString(7), Utc(reader.GetDateTime(8)),
        reader.IsDBNull(9) ? null : Utc(reader.GetDateTime(9)),
        reader.IsDBNull(10) ? [] : JsonSerializer.Deserialize<List<ProductOrderItem>>(reader.GetString(10))!);

    private static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
