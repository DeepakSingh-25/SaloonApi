namespace Beauty.Persistence;

public sealed class DatabaseConfigurationException(string code)
    : InvalidOperationException("The Saloon database connection is not configured correctly.")
{
    public string Code { get; } = code;
}
