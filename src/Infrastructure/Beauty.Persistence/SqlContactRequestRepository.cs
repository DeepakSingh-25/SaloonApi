using Beauty.Application;
using Beauty.Domain;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed class SqlContactRequestRepository(IConfiguration configuration) : IContactRequestRepository
{
    public async Task SaveAsync(ContactRequest request, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("""
            INSERT INTO dbo."ContactRequests"
              ("Id", "Reference", "CustomerName", "Mobile", "Email", "Service", "PreferredDate", "PreferredTime", "Requirements", "CreatedAtUtc")
            VALUES
              (@Id, @Reference, @CustomerName, @Mobile, @Email, @Service, @PreferredDate, @PreferredTime, @Requirements, @CreatedAtUtc)
            """, connection);
        command.Parameters.AddWithValue("@Id", request.Id);
        command.Parameters.AddWithValue("@Reference", request.Reference);
        command.Parameters.AddWithValue("@CustomerName", request.CustomerName);
        command.Parameters.AddWithValue("@Mobile", request.Mobile);
        command.Parameters.AddWithValue("@Email", request.Email);
        command.Parameters.AddWithValue("@Service", request.Service);
        command.Parameters.AddWithValue("@PreferredDate", NpgsqlDbType.Date, request.PreferredDate);
        command.Parameters.AddWithValue("@PreferredTime", NpgsqlDbType.Time, request.PreferredTime);
        command.Parameters.AddWithValue("@Requirements", NpgsqlDbType.Varchar, (object?)request.Requirements ?? DBNull.Value);
        command.Parameters.AddWithValue("@CreatedAtUtc", NpgsqlDbType.Timestamp, SaloonDatabase.Timestamp(request.CreatedAtUtc));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
