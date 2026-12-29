using System.Data;
using Npgsql;
using NpgsqlTypes;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record AdminUser(Guid Id, string Name, string Email, byte[] PasswordHash, byte[] PasswordSalt, int PasswordIterations);
public sealed record AdminMfaState(byte[]? SecretProtected, byte[]? PendingProtected, DateTime? PendingExpiresUtc, long? LastUsedStep);
public sealed record AdminContactRequest(string Reference, string CustomerName, string Mobile, string Email,
    string Service, DateOnly PreferredDate, TimeOnly PreferredTime, string? Requirements, string Status, DateTime CreatedAtUtc,
    string? InternalNotes, DateOnly? ConfirmedDate, TimeOnly? ConfirmedTime, DateTime? UpdatedAtUtc);

public sealed class AdminRepository(IConfiguration configuration)
{
    private NpgsqlConnection CreateConnection() => SaloonDatabase.Create(configuration);

    public async Task<bool> IsActiveAdminAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT COUNT(*)::integer FROM dbo.\"AdminUsers\" WHERE \"Id\" = @Id AND (SELECT COUNT(*)::integer FROM dbo.\"AdminUsers\") = 1", connection);
        command.Parameters.AddWithValue("@Id", id);
        return (int)(await command.ExecuteScalarAsync(cancellationToken) ?? 0) == 1;
    }

    public async Task<AdminUser?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT \"Id\", \"Name\", \"Email\", \"PasswordHash\", \"PasswordSalt\", \"PasswordIterations\" FROM dbo.\"AdminUsers\" WHERE lower(\"Email\") = lower(@Email) AND (SELECT COUNT(*)::integer FROM dbo.\"AdminUsers\") = 1", connection);
        command.Parameters.AddWithValue("@Email", email);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new AdminUser(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
            (byte[])reader[3], (byte[])reader[4], reader.GetInt32(5));
    }

    public async Task<AdminMfaState> GetMfaStateAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("SELECT \"TotpSecretProtected\", \"TotpPendingProtected\", \"TotpPendingExpiresUtc\", \"TotpLastUsedStep\" FROM dbo.\"AdminUsers\" WHERE \"Id\" = @Id", connection);
        command.Parameters.AddWithValue("@Id", id);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Admin account not found.");
        return new AdminMfaState(reader.IsDBNull(0) ? null : (byte[])reader[0], reader.IsDBNull(1) ? null : (byte[])reader[1],
            reader.IsDBNull(2) ? null : SaloonDatabase.Utc(reader.GetDateTime(2)), reader.IsDBNull(3) ? null : reader.GetInt64(3));
    }

    public async Task SavePendingMfaAsync(Guid id, byte[] protectedSecret, DateTime expiresUtc, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("UPDATE dbo.\"AdminUsers\" SET \"TotpPendingProtected\" = @Secret, \"TotpPendingExpiresUtc\" = @Expires WHERE \"Id\" = @Id AND \"TotpSecretProtected\" IS NULL", connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@Secret", protectedSecret);
        command.Parameters.AddWithValue("@Expires", NpgsqlDbType.Timestamp, SaloonDatabase.Timestamp(expiresUtc));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> EnableMfaAsync(Guid id, byte[] pendingProtected, long step, IReadOnlyList<byte[]> recoveryHashes, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (NpgsqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        await using var command = new NpgsqlCommand("UPDATE dbo.\"AdminUsers\" SET \"TotpSecretProtected\" = \"TotpPendingProtected\", \"TotpPendingProtected\" = NULL, \"TotpPendingExpiresUtc\" = NULL, \"TotpLastUsedStep\" = @Step WHERE \"Id\" = @Id AND \"TotpSecretProtected\" IS NULL AND \"TotpPendingProtected\" = @Pending AND \"TotpPendingExpiresUtc\" > (clock_timestamp() AT TIME ZONE 'UTC')", connection, transaction);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@Pending", pendingProtected);
        command.Parameters.AddWithValue("@Step", step);
        if (await command.ExecuteNonQueryAsync(cancellationToken) != 1) return false;
        foreach (var hash in recoveryHashes)
        {
            await using var insert = new NpgsqlCommand("INSERT INTO dbo.\"AdminRecoveryCodes\" (\"AdminId\", \"CodeHash\") VALUES (@Id, @Hash)", connection, transaction);
            insert.Parameters.AddWithValue("@Id", id);
            insert.Parameters.AddWithValue("@Hash", hash);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> TryUseTotpStepAsync(Guid id, long step, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("UPDATE dbo.\"AdminUsers\" SET \"TotpLastUsedStep\" = @Step WHERE \"Id\" = @Id AND \"TotpSecretProtected\" IS NOT NULL AND (\"TotpLastUsedStep\" IS NULL OR \"TotpLastUsedStep\" < @Step)", connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@Step", step);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<bool> TryConsumeRecoveryCodeAsync(Guid id, byte[] hash, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand("DELETE FROM dbo.\"AdminRecoveryCodes\" WHERE \"AdminId\" = @Id AND \"CodeHash\" = @Hash", connection);
        command.Parameters.AddWithValue("@Id", id);
        command.Parameters.AddWithValue("@Hash", hash);
        return await command.ExecuteNonQueryAsync(cancellationToken) == 1;
    }

    public async Task<(IReadOnlyList<AdminContactRequest> Items, int Total)> GetRequestsAsync(int page, int pageSize, string search, CancellationToken cancellationToken)
    {
        const string filter = "(@Search = '' OR strpos(lower(\"Reference\"), lower(@Search)) > 0 OR strpos(lower(\"CustomerName\"), lower(@Search)) > 0 OR strpos(lower(\"Mobile\"), lower(@Search)) > 0 OR strpos(lower(\"Email\"), lower(@Search)) > 0 OR strpos(lower(\"Service\"), lower(@Search)) > 0)";
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var count = new NpgsqlCommand($"SELECT COUNT(*)::integer FROM dbo.\"ContactRequests\" WHERE {filter}", connection);
        count.Parameters.Add("@Search", NpgsqlDbType.Varchar, 100).Value = search;
        var total = (int)(await count.ExecuteScalarAsync(cancellationToken) ?? 0);
        await using var command = new NpgsqlCommand($"""
            SELECT "Reference", "CustomerName", "Mobile", "Email", "Service", "PreferredDate", "PreferredTime",
                   "Requirements", "Status", "CreatedAtUtc", "InternalNotes", "ConfirmedDate", "ConfirmedTime", "UpdatedAtUtc"
            FROM dbo."ContactRequests"
            WHERE {filter}
            ORDER BY "CreatedAtUtc" DESC, "Id" DESC
            LIMIT @PageSize OFFSET @Offset
            """, connection);
        command.Parameters.Add("@Search", NpgsqlDbType.Varchar, 100).Value = search;
        command.Parameters.AddWithValue("@Offset", (page - 1) * pageSize);
        command.Parameters.AddWithValue("@PageSize", pageSize);
        var items = new List<AdminContactRequest>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            items.Add(ReadRequest(reader));
        return (items, total);
    }

    public async Task<AdminContactRequest?> UpdateRequestAsync(string reference, string status, string? notes,
        DateOnly? confirmedDate, TimeOnly? confirmedTime, CancellationToken cancellationToken)
    {
        await using var connection = CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var update = new NpgsqlCommand("""
            UPDATE dbo."ContactRequests"
            SET "Status" = @Status, "InternalNotes" = @Notes, "ConfirmedDate" = @ConfirmedDate,
                "ConfirmedTime" = @ConfirmedTime, "UpdatedAtUtc" = (clock_timestamp() AT TIME ZONE 'UTC')
            WHERE "Reference" = @Reference
            """, connection);
        update.Parameters.Add("@Reference", NpgsqlDbType.Varchar, 32).Value = reference;
        update.Parameters.Add("@Status", NpgsqlDbType.Varchar, 20).Value = status;
        update.Parameters.Add("@Notes", NpgsqlDbType.Varchar, 1000).Value = (object?)notes ?? DBNull.Value;
        update.Parameters.Add("@ConfirmedDate", NpgsqlDbType.Date).Value = confirmedDate is { } date
            ? date.ToDateTime(TimeOnly.MinValue) : DBNull.Value;
        update.Parameters.Add("@ConfirmedTime", NpgsqlDbType.Time).Value = confirmedTime is { } time
            ? time.ToTimeSpan() : DBNull.Value;
        if (await update.ExecuteNonQueryAsync(cancellationToken) != 1) return null;

        await using var select = new NpgsqlCommand("""
            SELECT "Reference", "CustomerName", "Mobile", "Email", "Service", "PreferredDate", "PreferredTime",
                   "Requirements", "Status", "CreatedAtUtc", "InternalNotes", "ConfirmedDate", "ConfirmedTime", "UpdatedAtUtc"
            FROM dbo."ContactRequests" WHERE "Reference" = @Reference
            """, connection);
        select.Parameters.Add("@Reference", NpgsqlDbType.Varchar, 32).Value = reference;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadRequest(reader) : null;
    }

    private static AdminContactRequest ReadRequest(NpgsqlDataReader reader) => new(
        reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3), reader.GetString(4),
        reader.GetFieldValue<DateOnly>(5), reader.GetFieldValue<TimeOnly>(6),
        reader.IsDBNull(7) ? null : reader.GetString(7), reader.GetString(8), SaloonDatabase.Utc(reader.GetDateTime(9)),
        reader.IsDBNull(10) ? null : reader.GetString(10),
        reader.IsDBNull(11) ? null : reader.GetFieldValue<DateOnly>(11),
        reader.IsDBNull(12) ? null : reader.GetFieldValue<TimeOnly>(12),
        reader.IsDBNull(13) ? null : SaloonDatabase.Utc(reader.GetDateTime(13)));
}
