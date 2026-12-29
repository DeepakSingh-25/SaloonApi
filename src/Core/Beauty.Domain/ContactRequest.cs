namespace Beauty.Domain;

public sealed record ContactRequest(
    Guid Id, string Reference, string CustomerName, string Mobile, string Email,
    string Service, DateOnly PreferredDate, TimeOnly PreferredTime,
    string? Requirements, DateTime CreatedAtUtc);
