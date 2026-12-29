namespace Beauty.Domain;

public sealed record ProductOrderItem(string ProductId, string ProductName, string Size, decimal UnitPrice, int Quantity);

public sealed record ProductOrder(
    Guid Id, string Reference, string CustomerName, string Mobile, string Email,
    string? Notes, decimal Total, IReadOnlyList<ProductOrderItem> Items, DateTime CreatedAtUtc);
