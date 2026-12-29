using Beauty.Application;
using Beauty.Domain;
using Beauty.Persistence;
using Npgsql;
using NpgsqlTypes;

namespace Beauty.Api;

public sealed record AdminOrderUpdate(string? Status, string? InternalNotes);

/// <summary>Orders from the shopping bag: customers place them, the owner manages them. No payment is taken.</summary>
public static class OrderEndpoints
{
    public static void MapOrderEndpoints(this WebApplication app)
    {
        app.MapPost("/api/orders", (ProductOrderInput input, ProductOrderRepository orders, SiteRepository site, CancellationToken token) =>
            ContentEndpoints.Guard("Your order could not be saved. Please try again.", async () =>
            {
                if (ProductOrderService.Validate(input) is { } error) return Results.BadRequest(new { error });
                if (await orders.FindReferenceAsync(input.RequestId!.Value, token) is { } saved) return Results.Ok(new { reference = saved });

                var products = (await site.ListProductsAsync(false, token)).ToDictionary(product => product.Id, StringComparer.OrdinalIgnoreCase);
                var items = new List<ProductOrderItem>();
                foreach (var line in input.Items!)
                {
                    if (!products.TryGetValue(line!.ProductId!, out var product))
                        return Results.Conflict(new { error = "A product in your bag is no longer available. Your bag has been updated, please check it." });
                    items.Add(new ProductOrderItem(product.Id, product.Name, product.Size, product.Price, line.Quantity!.Value));
                }
                var order = ProductOrderService.Create(input, items, DateTime.UtcNow);
                if (order.Total != input.Total)
                    return Results.Conflict(new { error = "A price has changed. Please check the new total and place your order again." });
                try { await orders.SaveAsync(order, token); }
                catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
                {
                    // The same order arrived twice at once. Report the one that was saved.
                    if (await orders.FindReferenceAsync(order.Id, token) is { } first) return Results.Ok(new { reference = first });
                    throw;
                }
                return Results.Created((string?)null, new { reference = order.Reference });
            })).RequireRateLimiting("orders");

        var admin = app.MapGroup("/api/admin/orders").RequireAuthorization("AdminFull");

        admin.MapGet("", (int? page, string? search, ProductOrderRepository orders, CancellationToken token) =>
            ContentEndpoints.Guard("Orders could not be loaded.", async () =>
            {
                var current = Math.Clamp(page ?? 1, 1, 100000);
                var query = search?.Trim() ?? "";
                if (query.Length > 100) return Results.BadRequest(new { error = "Search must be 100 characters or fewer." });
                var (items, total) = await orders.ListAsync(current, 20, query, token);
                return Results.Ok(new { items, total, page = current, pageSize = 20 });
            }));

        admin.MapPut("/{reference}", (string reference, AdminOrderUpdate input, ProductOrderRepository orders, CancellationToken token) =>
            ContentEndpoints.Guard("Order could not be saved. Please try again.", async () =>
            {
                if (reference.Length > 32) return Results.BadRequest(new { error = "Invalid order reference." });
                if (input.Status is not ("Pending" or "Confirmed" or "Completed" or "Cancelled"))
                    return Results.BadRequest(new { error = "Choose a valid order status." });
                var notes = input.InternalNotes?.Trim();
                if (notes?.Length > 1000) return Results.BadRequest(new { error = "Internal notes must be 1000 characters or fewer." });
                return await orders.UpdateAsync(reference, input.Status, string.IsNullOrEmpty(notes) ? null : notes, token) is { } updated
                    ? Results.Ok(updated) : Results.NotFound(new { error = "Order not found." });
            }));
    }
}
