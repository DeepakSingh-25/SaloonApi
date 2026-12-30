using System.Net.Sockets;
using System.Security.Authentication;
using System.Text.Json;
using Beauty.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Beauty.Api;

public sealed record SafeErrorDetails(string Category, string ExceptionType, string? SqlState, string? SocketError);

/// <summary>Writes allowlisted diagnostics only. Never logs exception messages or request/connection data.</summary>
public sealed class SafeErrorLog(IWebHostEnvironment environment, ILogger<SafeErrorLog> logger)
{
    private readonly object gate = new();
    private readonly string directory = Path.Combine(environment.ContentRootPath, "App_Data", "diagnostics");
    private const long MaxBytes = 2 * 1024 * 1024;

    public static SafeErrorDetails Classify(Exception error)
    {
        var chain = new List<Exception>();
        for (Exception? current = error; current is not null && chain.Count < 12; current = current.InnerException)
            chain.Add(current);
        if (chain.OfType<DatabaseConfigurationException>().FirstOrDefault() is { } config)
        {
            var code = config.Code is "missing_password" or "missing_username" or "missing_connection_string"
                or "invalid_connection_string" or "destination_not_allowed" ? config.Code : "invalid_configuration";
            return new("configuration." + code, nameof(DatabaseConfigurationException), null, null);
        }
        if (chain.OfType<PostgresException>().FirstOrDefault() is { } pg)
        {
            var state = pg.SqlState.Length == 5 && pg.SqlState.All(c => char.IsAsciiDigit(c) || c is >= 'A' and <= 'Z')
                ? pg.SqlState : null;
            var category = state switch
            {
                "28P01" or "28000" => "database.authentication",
                "3D000" => "database.missing_database",
                "42P01" or "42703" or "3F000" => "database.schema",
                "42501" => "database.permission",
                "53300" => "database.connection_limit",
                "57014" => "database.query_cancelled",
                _ => "database.query"
            };
            return new(category, nameof(PostgresException), state, null);
        }
        if (chain.Any(x => x is AuthenticationException))
            return new("connection.tls", nameof(AuthenticationException), null, null);
        if (chain.OfType<SocketException>().FirstOrDefault() is { } socket)
            return new(socket.SocketErrorCode is SocketError.HostNotFound or SocketError.TryAgain
                ? "connection.dns" : "connection.network", nameof(SocketException), null, socket.SocketErrorCode.ToString());
        if (chain.Any(x => x is TimeoutException))
            return new("connection.timeout", nameof(TimeoutException), null, null);
        if (chain.Any(x => x is NpgsqlException))
            return new("database.connection", nameof(NpgsqlException), null, null);
        return new("application.unexpected", error.GetType().Name, null, null);
    }

    public string Record(HttpContext context, Exception error, int statusCode)
    {
        var traceId = Guid.NewGuid().ToString("N");
        var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
        Write(new { timestampUtc = DateTimeOffset.UtcNow, traceId, route, statusCode, details = Classify(error) });
        return traceId;
    }

    public void RecordConfiguration(IConfiguration configuration)
    {
        try
        {
            using var connection = SaloonDatabase.Create(configuration);
            Write(new { timestampUtc = DateTimeOffset.UtcNow, eventName = "database_configuration", status = "present_not_connectivity_test" });
        }
        catch (DatabaseConfigurationException error)
        {
            Write(new { timestampUtc = DateTimeOffset.UtcNow, eventName = "database_configuration", details = Classify(error) });
        }
    }

    private void Write<T>(T entry)
    {
        var line = JsonSerializer.Serialize(entry);
        // Do not pass the original Exception object to any logging provider.
        logger.LogWarning("Saloon diagnostic {Diagnostic}", line);
        try
        {
            lock (gate)
            {
                Directory.CreateDirectory(directory);
                var file = Path.Combine(directory, "errors.jsonl");
                if (File.Exists(file) && new FileInfo(file).Length >= MaxBytes)
                    File.Move(file, Path.Combine(directory, "errors.previous.jsonl"), overwrite: true);
                File.AppendAllText(file, line + Environment.NewLine);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            logger.LogWarning("Saloon diagnostic file unavailable; use the console log. Category=diagnostic_storage_unavailable");
        }
    }
}

public sealed class ApiFailure(Exception exception, string message, int statusCode = StatusCodes.Status503ServiceUnavailable) : IResult
{
    public async Task ExecuteAsync(HttpContext context)
    {
        var traceId = context.RequestServices.GetRequiredService<SafeErrorLog>().Record(context, exception, statusCode);
        context.Response.Headers["X-Trace-Id"] = traceId;
        context.Response.Headers.CacheControl = "no-store";
        await Results.Json(new { error = message, traceId }, statusCode: statusCode).ExecuteAsync(context);
    }
}

public sealed class SafeExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested) { }
        catch (Exception error)
        {
            if (context.Response.HasStarted)
            {
                context.RequestServices.GetRequiredService<SafeErrorLog>().Record(context, error, 500);
                context.Abort();
                return;
            }
            context.Response.Clear();
            var database = error is NpgsqlException or DatabaseConfigurationException;
            await new ApiFailure(error, database
                ? "The service is temporarily unavailable. Please try again."
                : "The request could not be completed. Please try again.", database ? 503 : 500).ExecuteAsync(context);
        }
    }
}
