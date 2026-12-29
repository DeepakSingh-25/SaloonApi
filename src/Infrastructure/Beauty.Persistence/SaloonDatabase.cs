using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public static class SaloonDatabase
{
    // Saloon_Test is the throwaway database used by automated checks. Anything else is refused.
    public static SqlConnection Create(IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Saloon");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("ConnectionStrings:Saloon is required.");
        var catalog = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (!catalog.Equals("Saloon", StringComparison.OrdinalIgnoreCase)
            && !catalog.Equals("Saloon_Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("ConnectionStrings:Saloon must target the Saloon database.");
        return new SqlConnection(connectionString);
    }
}
