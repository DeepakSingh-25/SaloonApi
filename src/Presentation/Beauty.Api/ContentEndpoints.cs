using System.Text.RegularExpressions;
using Beauty.Persistence;
using Npgsql;
using NpgsqlTypes;

namespace Beauty.Api;

public sealed record ServiceInput(string? Name, decimal? Price, int? DurationMinutes, bool? IsAvailable, string? Group,
    string? Category, string? ImageKey, string? ImageAlt, string? Description, string? Detail,
    string[]? Benefits, string[]? Steps, bool? IsFeatured, int? SortOrder);
public sealed record ProductInput(string? Name, string? Category, string? Size, decimal? Price, string? Description,
    string? ImageKey, bool? IsAvailable, int? SortOrder);
public sealed record PhotoInput(string? Title, string? Category, string? ImageAlt, string? ImageKey,
    bool? IsTall, bool? IsVisible, int? SortOrder);

public sealed record NewsletterInput(string? Email);

/// <summary>Services, products, gallery, photos and website text: public reads and owner edits.</summary>
public static partial class ContentEndpoints
{
    private const int MaxImageBytes = 5 * 1024 * 1024;

    // Photos shipped with the website (beauty-studio-angular/public/assets/images).
    private static readonly string[] BuiltInImages =
    [
        "beauty.jpg", "body-spa.jpg", "bridal.jpg", "facial.jpg", "hair-spa.jpg", "hair.jpg", "hero.jpg", "nails.jpg",
        "product-cream.jpg", "product-lipstick.jpg", "product-oil.jpg", "product-serum.jpg", "products.jpg", "salon.jpg", "waxing.jpg"
    ];

    public static void MapContentEndpoints(this WebApplication app)
    {
        app.MapGet("/api/services", (BeautyServiceRepository services, CancellationToken token) =>
            Guard("Services are unavailable right now.", async () => Results.Ok(await services.ListAsync(false, token))));
        app.MapGet("/api/products", (SiteRepository site, CancellationToken token) =>
            Guard("Products are unavailable right now.", async () => Results.Ok(await site.ListProductsAsync(false, token))));
        app.MapGet("/api/gallery", (SiteRepository site, CancellationToken token) =>
            Guard("The gallery is unavailable right now.", async () => Results.Ok(await site.ListPhotosAsync(false, token))));
        app.MapGet("/api/content", (SiteRepository site, CancellationToken token) =>
            Guard("Website content is unavailable right now.", async () =>
                Results.Ok((await site.ListContentAsync(token)).ToDictionary(field => field.Key, field => field.Value))));
        app.MapGet("/api/images/{name}", (string name, SiteRepository site, HttpContext context, CancellationToken token) =>
            Guard("The photo is unavailable right now.", async () =>
            {
                if (name.Length > 40 || await site.GetImageAsync(name, token) is not { } image) return Results.NotFound();
                context.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
                context.Response.Headers["X-Content-Type-Options"] = "nosniff";
                return Results.File(image.Data, image.ContentType);
            }));

        app.MapPost("/api/newsletter", (NewsletterInput input, SiteRepository site, CancellationToken token) =>
            Guard("Your email could not be saved. Please try again.", async () =>
            {
                var email = input.Email?.Trim().ToLowerInvariant() ?? "";
                if (email.Length > 254 || !EmailPattern().IsMatch(email)) return Bad("Enter a valid email address.");
                await site.AddSubscriberAsync(email, token);
                return Results.NoContent();
            })).RequireRateLimiting("newsletter");

        var admin = app.MapGroup("/api/admin").RequireAuthorization("AdminFull");

        admin.MapGet("/services", (BeautyServiceRepository services, CancellationToken token) =>
            Guard("Services could not be loaded.", async () => Results.Ok(await services.ListAsync(true, token))));
        admin.MapPost("/services", (ServiceInput input, BeautyServiceRepository services, SiteRepository site, CancellationToken token) =>
            Guard("Treatment could not be created.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToService(NewId(input.Name!), input);
                await services.CreateAsync(item, token);
                return Results.Created($"/api/admin/services/{item.Id}", item);
            }));
        admin.MapPut("/services/{id}", (string id, ServiceInput input, BeautyServiceRepository services, SiteRepository site, CancellationToken token) =>
            Guard("Treatment could not be saved.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToService(id, input);
                return await services.UpdateAsync(item, token) ? Results.Ok(item) : Missing("Treatment");
            }));
        admin.MapDelete("/services/{id}", (string id, BeautyServiceRepository services, CancellationToken token) =>
            Guard("Treatment could not be deleted.", async () =>
                await services.DeleteAsync(id, token) ? Results.NoContent() : Missing("Treatment")));

        admin.MapGet("/products", (SiteRepository site, CancellationToken token) =>
            Guard("Products could not be loaded.", async () => Results.Ok(await site.ListProductsAsync(true, token))));
        admin.MapPost("/products", (ProductInput input, SiteRepository site, CancellationToken token) =>
            Guard("Product could not be created.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToProduct(NewId(input.Name!), input);
                await site.CreateProductAsync(item, token);
                return Results.Created($"/api/admin/products/{item.Id}", item);
            }));
        admin.MapPut("/products/{id}", (string id, ProductInput input, SiteRepository site, CancellationToken token) =>
            Guard("Product could not be saved.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToProduct(id, input);
                return await site.UpdateProductAsync(item, token) ? Results.Ok(item) : Missing("Product");
            }));
        admin.MapDelete("/products/{id}", (string id, SiteRepository site, CancellationToken token) =>
            Guard("Product could not be deleted.", async () =>
                await site.DeleteProductAsync(id, token) ? Results.NoContent() : Missing("Product")));

        admin.MapGet("/gallery", (SiteRepository site, CancellationToken token) =>
            Guard("The gallery could not be loaded.", async () => Results.Ok(await site.ListPhotosAsync(true, token))));
        admin.MapPost("/gallery", (PhotoInput input, SiteRepository site, CancellationToken token) =>
            Guard("Gallery photo could not be created.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToPhoto(NewId(input.Title!), input);
                await site.CreatePhotoAsync(item, token);
                return Results.Created($"/api/admin/gallery/{item.Id}", item);
            }));
        admin.MapPut("/gallery/{id}", (string id, PhotoInput input, SiteRepository site, CancellationToken token) =>
            Guard("Gallery photo could not be saved.", async () =>
            {
                if (await Check(Validate(input), input.ImageKey, site, token) is { } problem) return problem;
                var item = ToPhoto(id, input);
                return await site.UpdatePhotoAsync(item, token) ? Results.Ok(item) : Missing("Gallery photo");
            }));
        admin.MapDelete("/gallery/{id}", (string id, SiteRepository site, CancellationToken token) =>
            Guard("Gallery photo could not be deleted.", async () =>
                await site.DeletePhotoAsync(id, token) ? Results.NoContent() : Missing("Gallery photo")));

        admin.MapGet("/images", (SiteRepository site, CancellationToken token) =>
            Guard("Photos could not be loaded.", async () => Results.Ok((await site.ListImagesAsync(token)).Concat(BuiltInImages))));
        admin.MapPost("/images", (HttpRequest request, SiteRepository site, CancellationToken token) =>
            Guard("Photo could not be uploaded.", async () =>
            {
                var data = await ReadBody(request, token);
                if (data is null) return Bad("Choose a photo smaller than 5 MB.");
                // The type comes from the file's own bytes, never from what the browser claims.
                if (ImageType(data) is not { } type) return Bad("Choose a JPG, PNG or WebP photo.");
                var name = $"u-{Guid.NewGuid():N}";
                await site.SaveImageAsync(name, type, data, token);
                return Results.Created($"/api/images/{name}", new { name });
            }));
        admin.MapDelete("/images/{name}", (string name, SiteRepository site, CancellationToken token) =>
            Guard("Photo could not be deleted.", async () =>
            {
                if (name.Length > 40 || !await site.ImageExistsAsync(name, token)) return Missing("Uploaded photo");
                return await site.DeleteUnusedImageAsync(name, token) ? Results.NoContent()
                    : Results.Conflict(new { error = "This photo is still used on the website. Replace it there first." });
            }));

        admin.MapGet("/subscribers", (SiteRepository site, CancellationToken token) =>
            Guard("Subscribers could not be loaded.", async () => Results.Ok(await site.ListSubscribersAsync(token))));
        admin.MapDelete("/subscribers/{email}", (string email, SiteRepository site, CancellationToken token) =>
            Guard("Subscriber could not be removed.", async () =>
                await site.DeleteSubscriberAsync(email, token) ? Results.NoContent() : Missing("Subscriber")));

        admin.MapGet("/content", (SiteRepository site, CancellationToken token) =>
            Guard("Website content could not be loaded.", async () => Results.Ok(await site.ListContentAsync(token))));
        admin.MapPut("/content", (Dictionary<string, string?> input, SiteRepository site, CancellationToken token) =>
            Guard("Website content could not be saved.", async () =>
            {
                var fields = (await site.ListContentAsync(token)).ToDictionary(field => field.Key);
                var changes = new Dictionary<string, string>();
                foreach (var (key, raw) in input)
                {
                    if (!fields.TryGetValue(key, out var field)) return Bad("This content field does not exist.");
                    var value = (raw ?? "").Replace("\r\n", "\n").Trim();
                    if (ValidateContent(field, value) is { } error) return Bad($"{field.Page}, {field.Section}: {error}");
                    if (field.Kind == "image" && !await ImageExists(value, site, token))
                        return Bad($"{field.Page}, {field.Section}: choose a photo from the list.");
                    changes[key] = value;
                }
                string Current(string key) => changes.GetValueOrDefault(key) ?? fields[key].Value;
                if (string.CompareOrdinal(Current("booking.first"), Current("booking.last")) > 0)
                    return Bad("The first arrival time must be before the last one.");
                await site.SaveContentAsync(changes, token);
                return Results.Ok(await site.ListContentAsync(token));
            }));
    }

    public static async Task<bool> ImageExists(string? key, SiteRepository site, CancellationToken token) =>
        key is { Length: > 0 and <= 40 } && (BuiltInImages.Contains(key) || await site.ImageExistsAsync(key, token));

    internal static async Task<IResult> Guard(string error, Func<Task<IResult>> action)
    {
        try { return await action(); }
        catch (NpgsqlException) { return Results.Json(new { error }, statusCode: 503); }
    }

    private static IResult Bad(string error) => Results.BadRequest(new { error });
    private static IResult Missing(string what) => Results.NotFound(new { error = $"{what} not found." });

    private static async Task<IResult?> Check(string? error, string? imageKey, SiteRepository site, CancellationToken token) =>
        error is not null ? Bad(error)
        : await ImageExists(imageKey, site, token) ? null : Bad("Choose a photo from the list.");

    private static string? Validate(ServiceInput input) =>
        Text(input.Name, 2, 120, "Name") ?? Price(input.Price)
        ?? (input.DurationMinutes is >= 5 and <= 600 ? null : "Duration must be 5 to 600 minutes.")
        ?? Text(input.Group, 2, 40, "Menu group") ?? Text(input.Category, 2, 80, "Category")
        ?? Text(input.ImageAlt, 0, 200, "Photo description") ?? Text(input.Description, 5, 500, "Short description")
        ?? Text(input.Detail, 5, 2000, "Full description")
        ?? Text(string.Join('\n', input.Benefits ?? []), 0, 2000, "What’s included")
        ?? Text(string.Join('\n', input.Steps ?? []), 0, 2000, "Visit steps") ?? Order(input.SortOrder);

    private static string? Validate(ProductInput input) =>
        Text(input.Name, 2, 120, "Name") ?? Text(input.Category, 2, 40, "Category") ?? Text(input.Size, 1, 40, "Size")
        ?? Price(input.Price) ?? Text(input.Description, 5, 500, "Description") ?? Order(input.SortOrder);

    private static string? Validate(PhotoInput input) =>
        Text(input.Title, 2, 120, "Title") ?? Text(input.Category, 2, 40, "Category")
        ?? Text(input.ImageAlt, 0, 200, "Photo description") ?? Order(input.SortOrder);

    private static string? Text(string? value, int min, int max, string label)
    {
        var length = value?.Trim().Length ?? 0;
        return length >= min && length <= max ? null
            : min == 0 ? $"{label} must be {max} characters or fewer." : $"{label} must have {min} to {max} characters.";
    }

    private static string? Price(decimal? price) =>
        price is >= 0 and <= 1_000_000 && decimal.Round(price.Value, 2) == price.Value
            ? null : "Enter a price from 0 to 1,000,000 with at most two decimals.";

    private static string? Order(int? order) =>
        order is >= 0 and <= 10000 ? null : "Display order must be between 0 and 10000.";

    private static string? ValidateContent(ContentField field, string value)
    {
        if (value.Length == 0) return field.IsRequired ? $"“{field.Label}” cannot be empty." : null;
        if (value.Length > field.MaxLength) return $"“{field.Label}” must be {field.MaxLength} characters or fewer.";
        return field.Kind switch
        {
            "url" when !Uri.TryCreate(value, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
                => $"“{field.Label}” must be a full link starting with https://.",
            "email" when !EmailPattern().IsMatch(value) => $"“{field.Label}” must be a valid email address.",
            "phone" when !PhonePattern().IsMatch(value) => $"“{field.Label}” must include the country code, for example +91 98765 43210.",
            "time" when !TimePattern().IsMatch(value) => $"“{field.Label}” must be on the hour or half hour.",
            "day" when !Enum.GetNames<DayOfWeek>().Contains(value) => $"“{field.Label}” must be a day of the week.",
            _ => null
        };
    }

    private static BeautyServiceSetting ToService(string id, ServiceInput input) => new(id, input.Name!.Trim(), input.Price!.Value,
        input.DurationMinutes!.Value, input.IsAvailable ?? false, input.Group!.Trim(), input.Category!.Trim(), input.ImageKey!,
        input.ImageAlt?.Trim() ?? "", input.Description!.Trim(), input.Detail!.Trim(), Lines(input.Benefits), Lines(input.Steps),
        input.IsFeatured ?? false, input.SortOrder!.Value, DateTime.UtcNow);

    private static BeautyProduct ToProduct(string id, ProductInput input) => new(id, input.Name!.Trim(), input.Category!.Trim(),
        input.Size!.Trim(), input.Price!.Value, input.Description!.Trim(), input.ImageKey!, input.IsAvailable ?? false, input.SortOrder!.Value);

    private static GalleryPhoto ToPhoto(string id, PhotoInput input) => new(id, input.Title!.Trim(), input.Category!.Trim(),
        input.ImageAlt?.Trim() ?? "", input.ImageKey!, input.IsTall ?? false, input.IsVisible ?? false, input.SortOrder!.Value);

    private static string[] Lines(string[]? lines) =>
        [.. (lines ?? []).Select(line => (line ?? "").ReplaceLineEndings(" ").Trim()).Where(line => line.Length > 0)];

    private static string NewId(string name)
    {
        var slug = NotSlug().Replace(name.ToLowerInvariant(), "-").Trim('-');
        if (slug.Length > 60) slug = slug[..60].Trim('-');
        return $"{(slug.Length == 0 ? "item" : slug)}-{Guid.NewGuid().ToString("N")[..6]}";
    }

    private static async Task<byte[]?> ReadBody(HttpRequest request, CancellationToken token)
    {
        if (request.ContentLength > MaxImageBytes) return null;
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, token)) > 0)
        {
            if (buffer.Length + read > MaxImageBytes) return null;
            buffer.Write(chunk, 0, read);
        }
        return buffer.ToArray();
    }

    private static string? ImageType(ReadOnlySpan<byte> data) =>
        data.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]) ? "image/jpeg"
        : data.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]) ? "image/png"
        : data.Length > 12 && data.StartsWith("RIFF"u8) && data[8..].StartsWith("WEBP"u8) ? "image/webp" : null;

    [GeneratedRegex("[^a-z0-9]+")] private static partial Regex NotSlug();
    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")] private static partial Regex EmailPattern();
    [GeneratedRegex(@"^\+?[1-9][\d\s-]{9,18}$")] private static partial Regex PhonePattern();
    [GeneratedRegex(@"^([01]\d|2[0-3]):(00|30)$")] private static partial Regex TimePattern();
}
