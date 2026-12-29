using System.Text.RegularExpressions;
using Beauty.Domain;

namespace Beauty.Application;

public sealed record ContactRequestInput(string? CustomerName, string? Mobile, string? Email,
    string? Service, string? Date, string? Time, string? Requirements);

public interface IContactRequestRepository
{
    Task SaveAsync(ContactRequest request, CancellationToken cancellationToken);
}

public static class ContactRequestService
{
    /// <summary>Half-hour arrival times from first to last, inclusive.</summary>
    public static (string Value, string Label)[] Slots(TimeOnly first, TimeOnly last)
    {
        var slots = new List<(string, string)>();
        for (var minutes = first.Hour * 60 + first.Minute; minutes <= last.Hour * 60 + last.Minute; minutes += 30)
        {
            var hour = minutes / 60;
            slots.Add(($"{hour:00}:{minutes % 60:00}", $"{(hour + 11) % 12 + 1}:{minutes % 60:00} {(hour < 12 ? "AM" : "PM")}"));
        }
        return [.. slots];
    }

    public static string? ValidateContact(string? customerName, string? mobileNumber, string? emailAddress)
    {
        var name = customerName?.Trim();
        if (name is null || name.Length is < 2 or > 100) return "Enter a name of 2 to 100 characters.";
        var mobile = Regex.Replace(mobileNumber ?? "", @"[\s()+-]", "");
        if (!Regex.IsMatch(mobile, @"^(91)?[6-9]\d{9}$")) return "Enter a valid Indian mobile number.";
        var email = emailAddress?.Trim();
        if (email is null || email.Length > 254 || !Regex.IsMatch(email, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            return "Enter a valid email address.";
        return null;
    }

    /// <summary>The ten digits, without spaces or the +91 prefix.</summary>
    public static string NormalizeMobile(string mobile)
    {
        var digits = Regex.Replace(mobile, @"[\s()+-]", "");
        return digits.Length == 12 ? digits[2..] : digits;
    }

    public static string? Validate(ContactRequestInput input, DateTime utcNow, (string Value, string Label)[] slots)
    {
        if (ValidateContact(input.CustomerName, input.Mobile, input.Email) is { } error) return error;
        if (string.IsNullOrWhiteSpace(input.Service) || input.Service.Length > 80) return "Choose a valid treatment.";
        if (!DateOnly.TryParseExact(input.Date, "yyyy-MM-dd", out var date)) return "Choose a valid date.";
        if (!slots.Any(item => item.Value == input.Time) || !TimeOnly.TryParseExact(input.Time, "HH:mm", out var time))
            return "Choose a valid time.";
        var indiaNow = TimeZoneInfo.ConvertTimeFromUtc(utcNow, TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata"));
        if (date.ToDateTime(time) <= indiaNow) return "Choose a future appointment time.";
        if (input.Requirements?.Trim().Length > 1000) return "Keep notes under 1,000 characters.";
        return null;
    }

    public static ContactRequest Create(ContactRequestInput input, DateTime utcNow)
    {
        var id = Guid.NewGuid();
        return new ContactRequest(id, $"BS-{id.ToString("N")[..10].ToUpperInvariant()}",
            input.CustomerName!.Trim(), NormalizeMobile(input.Mobile!), input.Email!.Trim(), input.Service!,
            DateOnly.ParseExact(input.Date!, "yyyy-MM-dd"), TimeOnly.ParseExact(input.Time!, "HH:mm"),
            string.IsNullOrWhiteSpace(input.Requirements) ? null : input.Requirements.Trim(), utcNow);
    }
}
