using Beauty.Domain;

namespace Beauty.Application;

public sealed record OrderLineInput(string? ProductId, int? Quantity);

/// <summary>RequestId makes a retry safe. Total is what the customer saw; prices always come from the database.</summary>
public sealed record ProductOrderInput(Guid? RequestId, string? CustomerName, string? Mobile, string? Email,
    string? Notes, decimal? Total, OrderLineInput?[]? Items);

public static class ProductOrderService
{
    public static string? Validate(ProductOrderInput input)
    {
        if (input.RequestId is null || input.RequestId == Guid.Empty) return "The order could not be read. Please refresh the page.";
        if (ContactRequestService.ValidateContact(input.CustomerName, input.Mobile, input.Email) is { } error) return error;
        if (input.Notes?.Trim().Length > 1000) return "Keep notes under 1,000 characters.";
        if (input.Items is not { Length: > 0 and <= 100 }) return "Your bag is empty.";
        if (input.Items.Any(item => string.IsNullOrWhiteSpace(item?.ProductId) || item.Quantity is not (>= 1 and <= 99)))
            return "Choose a quantity from 1 to 99 for every product.";
        if (input.Items.DistinctBy(item => item!.ProductId, StringComparer.OrdinalIgnoreCase).Count() != input.Items.Length)
            return "Each product can be listed only once.";
        return input.Total is null ? "The order total is missing." : null;
    }

    public static ProductOrder Create(ProductOrderInput input, IReadOnlyList<ProductOrderItem> items, DateTime utcNow) => new(
        input.RequestId!.Value, $"PO-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}", input.CustomerName!.Trim(),
        ContactRequestService.NormalizeMobile(input.Mobile!), input.Email!.Trim(),
        string.IsNullOrWhiteSpace(input.Notes) ? null : input.Notes.Trim(),
        items.Sum(item => item.UnitPrice * item.Quantity), items, utcNow);
}
