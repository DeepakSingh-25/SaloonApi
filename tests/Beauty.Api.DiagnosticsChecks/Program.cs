using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Text.Json;
using Beauty.Api;
using Beauty.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using Npgsql;

const string secret = "SENTINEL_PASSWORD_NEVER_LOG";
var checks = 0;
void Check(bool condition, string reason)
{
    if (!condition) throw new Exception(reason);
    checks++;
}
var cases = new (Exception Error, string Category)[]
{
    (new DatabaseConfigurationException("missing_password"), "configuration.missing_password"),
    (new DatabaseConfigurationException(secret), "configuration.invalid_configuration"),
    (new PostgresException(secret, "ERROR", "ERROR", "28P01"), "database.authentication"),
    (new PostgresException(secret, "ERROR", "ERROR", "42P01"), "database.schema"),
    (new PostgresException(secret, "ERROR", "ERROR", "42501"), "database.permission"),
    (new NpgsqlException(secret, new AuthenticationException(secret)), "connection.tls"),
    (new NpgsqlException(secret, new SocketException((int)SocketError.HostNotFound)), "connection.dns"),
    (new NpgsqlException(secret, new SocketException((int)SocketError.ConnectionRefused)), "connection.network"),
    (new NpgsqlException(secret, new TimeoutException(secret)), "connection.timeout"),
    (new InvalidOperationException(secret), "application.unexpected")
};
foreach (var item in cases)
{
    var diagnostic = SafeErrorLog.Classify(item.Error);
    Check(diagnostic.Category == item.Category, "Incorrect failure classification");
    Check(!JsonSerializer.Serialize(diagnostic).Contains(secret), "Diagnostic exposed original error text");
}

var directory = Path.Combine(Path.GetTempPath(), "saloon-diagnostics-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(directory);
var capture = new CaptureLogger();
using var provider = new ServiceCollection().AddLogging().AddOptions()
    .AddSingleton<IWebHostEnvironment>(new TestEnvironment(directory))
    .AddSingleton<ILogger<SafeErrorLog>>(capture).AddSingleton<SafeErrorLog>().BuildServiceProvider();
var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["ConnectionStrings:Saloon"] = $"Host={SaloonDatabase.NeonHost};Database=neondb;Username=neondb_owner"
}).Build();
provider.GetRequiredService<SafeErrorLog>().RecordConfiguration(config);

foreach (var item in cases)
{
    var context = new DefaultHttpContext { RequestServices = provider };
    context.Request.QueryString = new QueryString("?password=" + secret);
    context.Request.Headers.Authorization = "Bearer " + secret;
    context.Response.Body = new MemoryStream();
    var middleware = new SafeExceptionMiddleware(_ => Task.FromException(item.Error));
    await middleware.InvokeAsync(context);
    var body = Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
    Check(!body.Contains(secret), "Response exposed secret");
    Check(context.Response.StatusCode == (item.Error is InvalidOperationException and not DatabaseConfigurationException ? 500 : 503), "Incorrect failure status");
    var trace = JsonDocument.Parse(body).RootElement.GetProperty("traceId").GetString();
    Check(trace == context.Response.Headers["X-Trace-Id"].ToString() && trace?.Length == 32, "Trace correlation failed");
}

var log = File.ReadAllText(Path.Combine(directory, "App_Data", "diagnostics", "errors.jsonl"));
Check(!log.Contains(secret) && !capture.Text.ToString().Contains(secret), "Secret reached file or ILogger");
Check(log.Contains("configuration.missing_password"), "Missing credential diagnosis absent");
Check(!log.Contains("Authorization") && !log.Contains("Bearer"), "Request headers were logged");
Console.WriteLine($"Safe diagnostics checks passed ({checks} assertions). Synthetic logs: {directory}");

sealed class CaptureLogger : ILogger<SafeErrorLog>
{
    public StringBuilder Text { get; } = new();
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public bool IsEnabled(LogLevel logLevel) => true;
    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (exception is not null) throw new Exception("Raw exception passed to logger");
        Text.AppendLine(formatter(state, exception));
    }
}
sealed class TestEnvironment(string root) : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "DiagnosticsChecks";
    public string EnvironmentName { get; set; } = "Production";
    public string ContentRootPath { get; set; } = root;
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = root;
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
}
