using Npgsql;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public static class SaloonDatabase
{
    public const string NeonHost = "ep-square-river-bsyv5myq.c-7.ap-southeast-1.aws.neon.tech";

    public static NpgsqlConnection Create(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Saloon");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Saloon is required.");
        NpgsqlConnectionStringBuilder settings;
        try { settings = new NpgsqlConnectionStringBuilder(connectionString); }
        catch (ArgumentException)
        {
            throw new InvalidOperationException("ConnectionStrings:Saloon must be a valid PostgreSQL connection string.");
        }
        var neon = string.Equals(settings.Host, NeonHost, StringComparison.OrdinalIgnoreCase)
            && settings.Database == "neondb" && settings.Port == 5432;
        var isolatedTest = (settings.Host is "localhost" or "127.0.0.1" or "::1")
            && settings.Database == "saloon_test" && settings.Port == 55439;
        if (!neon && !isolatedTest)
            throw new InvalidOperationException("Only the Saloon Neon endpoint or the isolated local saloon_test database is allowed.");
        if (neon) settings.SslMode = SslMode.VerifyFull;
        settings.Timezone = "UTC";
        settings.IncludeErrorDetail = false;
        settings.LogParameters = false;
        settings.PersistSecurityInfo = false;
        return new NpgsqlConnection(settings.ConnectionString);
    }

    // Migrated datetime2 columns store UTC wall-clock values without a timezone.
    public static DateTime Timestamp(DateTime value) => DateTime.SpecifyKind(
        value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value, DateTimeKind.Unspecified);

    public static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
