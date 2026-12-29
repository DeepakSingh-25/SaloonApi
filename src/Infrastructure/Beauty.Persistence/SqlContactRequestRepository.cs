using Beauty.Application;
using Beauty.Domain;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed class SqlContactRequestRepository(IConfiguration configuration) : IContactRequestRepository
{
    public async Task SaveAsync(ContactRequest request, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand("""
            INSERT INTO dbo.ContactRequests
              (Id, Reference, CustomerName, Mobile, Email, Service, PreferredDate, PreferredTime, Requirements, CreatedAtUtc)
            VALUES
              (@Id, @Reference, @CustomerName, @Mobile, @Email, @Service, @PreferredDate, @PreferredTime, @Requirements, @CreatedAtUtc)
            """, connection);
        command.Parameters.AddWithValue("@Id", request.Id);
        command.Parameters.AddWithValue("@Reference", request.Reference);
        command.Parameters.AddWithValue("@CustomerName", request.CustomerName);
        command.Parameters.AddWithValue("@Mobile", request.Mobile);
        command.Parameters.AddWithValue("@Email", request.Email);
        command.Parameters.AddWithValue("@Service", request.Service);
        command.Parameters.AddWithValue("@PreferredDate", request.PreferredDate.ToDateTime(TimeOnly.MinValue));
        command.Parameters.AddWithValue("@PreferredTime", request.PreferredTime.ToTimeSpan());
        command.Parameters.AddWithValue("@Requirements", (object?)request.Requirements ?? DBNull.Value);
        command.Parameters.AddWithValue("@CreatedAtUtc", request.CreatedAtUtc);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
