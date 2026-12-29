using Beauty.Application;
using Beauty.Api;
using Beauty.Persistence;
using Npgsql;
using NpgsqlTypes;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.DataProtection;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Beauty Studio API", Version = "v1" });
});
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables().AddCommandLine(args);
var ownerEmail = builder.Configuration["Admin:OwnerEmail"]?.Trim().ToLowerInvariant()
    ?? throw new InvalidOperationException("Admin:OwnerEmail is required.");
var codeSalt = Convert.FromHexString(builder.Configuration["Admin:CodeSalt"]
    ?? throw new InvalidOperationException("Admin:CodeSalt is required."));
var codeHash = Convert.FromHexString(builder.Configuration["Admin:CodeHash"]
    ?? throw new InvalidOperationException("Admin:CodeHash is required."));
var keyDirectory = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
Directory.CreateDirectory(keyDirectory);
var dataProtection = builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
if (OperatingSystem.IsWindows()) dataProtection.ProtectKeysWithDpapi();
builder.Services.AddScoped<IContactRequestRepository, SqlContactRequestRepository>();
builder.Services.AddScoped<AdminRepository>();
builder.Services.AddScoped<BeautyServiceRepository>();
builder.Services.AddScoped<BeautyOfferRepository>();
builder.Services.AddScoped<SiteRepository>();
builder.Services.AddScoped<ProductOrderRepository>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminFull", policy => policy.RequireClaim("mfa", "complete").RequireRole("Admin"));
    options.AddPolicy("AdminPending", policy => policy.RequireClaim("mfa", "pending"));
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "beauty_admin";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    options.ExpireTimeSpan = TimeSpan.FromHours(2);
    options.SlidingExpiration = false;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
    options.Events.OnValidatePrincipal = async context =>
    {
        var id = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        var repository = context.HttpContext.RequestServices.GetRequiredService<AdminRepository>();
        if (!Guid.TryParse(id, out var adminId)
            || !string.Equals(context.Principal?.FindFirstValue(ClaimTypes.Email), ownerEmail, StringComparison.OrdinalIgnoreCase)
            || !await repository.IsActiveAdminAsync(adminId, context.HttpContext.RequestAborted))
            context.RejectPrincipal();
    };
});
builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("admin-auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ =>
            new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(5) }));
    options.AddPolicy("newsletter", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ =>
            new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
    options.AddPolicy("orders", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ =>
            new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(5) }));
    options.RejectionStatusCode = 429;
});
var app = builder.Build();
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("v1/swagger.json", "Beauty Studio API v1");
        options.DocumentTitle = "Beauty Studio API";
        options.UseRequestInterceptor("function (request) { request.headers['X-Requested-With'] = 'XMLHttpRequest'; return request; }");
    });
}
app.Use(async (context, next) =>
{
    if (context.Request.Path.StartsWithSegments("/api/admin"))
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "DENY";
        context.Response.Headers["Referrer-Policy"] = "no-referrer";
        var local = IsLocalOwnerSetupRequest(context);
        if (!context.Request.IsHttps && !local)
        {
            context.Response.StatusCode = 403;
            return;
        }
        if ((HttpMethods.IsPost(context.Request.Method) || HttpMethods.IsPut(context.Request.Method)
                || HttpMethods.IsPatch(context.Request.Method) || HttpMethods.IsDelete(context.Request.Method))
            && context.Request.Headers["X-Requested-With"] != "XMLHttpRequest")
        {
            context.Response.StatusCode = 403;
            return;
        }
    }
    await next(context);
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapContentEndpoints();
app.MapOrderEndpoints();

app.MapGet("/api/offers", async (BeautyOfferRepository offers, CancellationToken cancellationToken) =>
{
    try { return Results.Ok(await offers.ListAsync(false, IndiaToday(), cancellationToken)); }
    catch (NpgsqlException) { return Results.Json(new { error = "Offers are unavailable right now." }, statusCode: 503); }
});

app.MapGet("/api/contact/options", async (BeautyServiceRepository services, SiteRepository site, CancellationToken cancellationToken) =>
{
    try
    {
        var available = await services.ListAsync(false, cancellationToken);
        var (slots, closedDay) = await BookingRules(site, cancellationToken);
        return Results.Ok(new
        {
            treatments = available.Select(item => new { value = item.Id, label = item.Name })
                .Append(new { value = "consultation", label = "A personal consultation / package" }),
            timeSlots = slots.Select(item => new { value = item.Value, label = item.Label }),
            closedDay,
            timeZone = "Asia/Kolkata"
        });
    }
    catch (NpgsqlException) { return Results.Json(new { error = "Treatments are unavailable right now." }, statusCode: 503); }
});

app.MapPost("/api/contact/requests", async (ContactRequestInput input,
    IContactRequestRepository repository, BeautyServiceRepository services, SiteRepository site, CancellationToken cancellationToken) =>
{
    var now = DateTime.UtcNow;
    try
    {
        var (slots, closedDay) = await BookingRules(site, cancellationToken);
        var error = ContactRequestService.Validate(input, now, slots);
        if (error is not null) return Results.BadRequest(new { error });
        if (DateOnly.ParseExact(input.Date!, "yyyy-MM-dd").DayOfWeek.ToString() == closedDay)
            return Results.BadRequest(new { error = $"The studio is closed on {closedDay}s. Please choose another date." });
        if (input.Service != "consultation" && !await services.IsAvailableAsync(input.Service!, cancellationToken))
            return Results.BadRequest(new { error = "This treatment is currently unavailable. Please choose another." });
    }
    catch (NpgsqlException) { return Results.Json(new { error = "Treatments are unavailable right now." }, statusCode: 503); }

    var request = ContactRequestService.Create(input, now);
    try
    {
        await repository.SaveAsync(request, cancellationToken);
    }
    catch (Exception exception) when (exception is NpgsqlException or InvalidOperationException)
    {
        return Results.Json(new { error = "The request could not be saved. Please try again." }, statusCode: 503);
    }

    return Results.Created($"/api/contact/requests/{request.Reference}", new
    {
        reference = request.Reference,
        status = "Pending",
        createdAtUtc = request.CreatedAtUtc
    });
});

app.MapPost("/api/admin/login", async (AdminCredentials input, AdminRepository repository,
    HttpContext context, CancellationToken cancellationToken) =>
{
    var email = input.Email?.Trim().ToLowerInvariant() ?? "";
    var user = email == ownerEmail ? await repository.FindByEmailAsync(email, cancellationToken) : null;
    // Derive a hash for unknown accounts too, so invalid email and password take similar time.
    var hash = Rfc2898DeriveBytes.Pbkdf2(input.Password ?? "", user?.PasswordSalt ?? new byte[16],
        user?.PasswordIterations ?? 210_000, HashAlgorithmName.SHA256, 32);
    if (user is null || !CryptographicOperations.FixedTimeEquals(hash, user.PasswordHash))
        return Results.Json(new { error = "Invalid email or password." }, statusCode: 401);
    await SignIn(context, user, false);
    return Results.Ok(new { name = user.Name, email = user.Email, mfaRequired = true, setupRequired = false });
}).RequireRateLimiting("admin-auth");



app.MapPost("/api/admin/mfa/verify", async (AdminCodeInput input, ClaimsPrincipal principal,
    AdminRepository repository, HttpContext context, CancellationToken cancellationToken) =>
{
    var code = input.Code?.Trim() ?? "";
    if (code.Length != 6 || !code.All(char.IsAsciiDigit))
        return Results.Json(new { error = "Enter the six-digit security code." }, statusCode: 401);
    var enteredHash = Rfc2898DeriveBytes.Pbkdf2(code, codeSalt, 210_000, HashAlgorithmName.SHA256, 32);
    if (!CryptographicOperations.FixedTimeEquals(enteredHash, codeHash))
        return Results.Json(new { error = "Invalid security code." }, statusCode: 401);
    var user = await repository.FindByEmailAsync(principal.FindFirstValue(ClaimTypes.Email)!, cancellationToken);
    if (user is null) return Results.Unauthorized();
    await SignIn(context, user, true);
    return Results.Ok(new { name = user.Name, email = user.Email });
}).RequireAuthorization("AdminPending").RequireRateLimiting("admin-auth");

app.MapGet("/api/admin/me", (ClaimsPrincipal user) => Results.Ok(new
{
    name = user.Identity?.Name,
    email = user.FindFirstValue(ClaimTypes.Email)
})).RequireAuthorization("AdminFull");

app.MapPost("/api/admin/logout", async (HttpContext context) =>
{
    await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.NoContent();
}).RequireAuthorization();

app.MapGet("/api/admin/requests", async (int? page, string? search, AdminRepository repository, CancellationToken cancellationToken) =>
{
    var current = Math.Clamp(page ?? 1, 1, 100000);
    var query = search?.Trim() ?? "";
    if (query.Length > 100) return Results.BadRequest(new { error = "Search must be 100 characters or fewer." });
    var (items, total) = await repository.GetRequestsAsync(current, 20, query, cancellationToken);
    return Results.Ok(new { items, total, page = current, pageSize = 20 });
}).RequireAuthorization("AdminFull");

app.MapGet("/api/admin/offers", async (BeautyOfferRepository offers, CancellationToken cancellationToken) =>
{
    try { return Results.Ok(await offers.ListAsync(true, IndiaToday(), cancellationToken)); }
    catch (NpgsqlException) { return Results.Json(new { error = "Offers could not be loaded." }, statusCode: 503); }
}).RequireAuthorization("AdminFull");

app.MapPost("/api/admin/offers", async (AdminOfferInput input, BeautyOfferRepository offers,
    SiteRepository site, CancellationToken cancellationToken) =>
{
    var error = ValidateOffer(input);
    if (error is not null) return Results.BadRequest(new { error });
    var offer = ToOffer(Guid.NewGuid().ToString("N"), input);
    try
    {
        if (!await ContentEndpoints.ImageExists(input.ImageKey, site, cancellationToken))
            return Results.BadRequest(new { error = "Choose a photo from the list." });
        return Results.Created($"/api/admin/offers/{offer.Id}", await offers.CreateAsync(offer, cancellationToken));
    }
    catch (NpgsqlException) { return Results.Json(new { error = "Offer could not be created." }, statusCode: 503); }
}).RequireAuthorization("AdminFull");

app.MapPut("/api/admin/offers/{id}", async (string id, AdminOfferInput input,
    BeautyOfferRepository offers, SiteRepository site, CancellationToken cancellationToken) =>
{
    if (id.Length is < 1 or > 80) return Results.BadRequest(new { error = "Invalid offer ID." });
    var error = ValidateOffer(input);
    if (error is not null) return Results.BadRequest(new { error });
    try
    {
        if (!await ContentEndpoints.ImageExists(input.ImageKey, site, cancellationToken))
            return Results.BadRequest(new { error = "Choose a photo from the list." });
        var updated = await offers.UpdateAsync(ToOffer(id, input), cancellationToken);
        return updated is null ? Results.NotFound(new { error = "Offer not found." }) : Results.Ok(updated);
    }
    catch (NpgsqlException) { return Results.Json(new { error = "Offer could not be saved." }, statusCode: 503); }
}).RequireAuthorization("AdminFull");

app.MapDelete("/api/admin/offers/{id}", async (string id, BeautyOfferRepository offers, CancellationToken cancellationToken) =>
{
    try
    {
        return await offers.DeleteAsync(id, cancellationToken)
            ? Results.NoContent() : Results.NotFound(new { error = "Offer not found." });
    }
    catch (NpgsqlException) { return Results.Json(new { error = "Offer could not be deleted." }, statusCode: 503); }
}).RequireAuthorization("AdminFull");

app.MapPut("/api/admin/requests/{reference}", async (string reference, AdminRequestUpdate input,
    AdminRepository repository, CancellationToken cancellationToken) =>
{
    if (reference.Length is < 1 or > 32)
        return Results.BadRequest(new { error = "Invalid request reference." });
    var status = input.Status?.Trim() ?? "";
    if (status is not ("Pending" or "Confirmed" or "Completed" or "Cancelled"))
        return Results.BadRequest(new { error = "Choose a valid request status." });
    var notes = input.InternalNotes?.Trim();
    if (notes?.Length > 1000)
        return Results.BadRequest(new { error = "Internal notes must be 1000 characters or fewer." });
    if (input.ConfirmedDate.HasValue != input.ConfirmedTime.HasValue)
        return Results.BadRequest(new { error = "Enter both confirmed date and time." });
    if (status is "Confirmed" or "Completed" && input.ConfirmedDate is null)
        return Results.BadRequest(new { error = "Confirmed date and time are required for this status." });
    if (status == "Confirmed" && input.ConfirmedDate < DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Kolkata")))
        return Results.BadRequest(new { error = "Confirmed date cannot be in the past." });
    try
    {
        var updated = await repository.UpdateRequestAsync(reference, status, string.IsNullOrEmpty(notes) ? null : notes,
            input.ConfirmedDate, input.ConfirmedTime, cancellationToken);
        return updated is null ? Results.NotFound(new { error = "Request not found." }) : Results.Ok(updated);
    }
    catch (NpgsqlException)
    {
        return Results.Json(new { error = "Request could not be saved. Please try again." }, statusCode: 503);
    }
}).RequireAuthorization("AdminFull");

app.MapGet("/", () => app.Environment.IsDevelopment()
    ? Results.Redirect("/swagger")
    : Results.Text("Saloon API is running")).ExcludeFromDescription();

app.Run();

static Task SignIn(HttpContext context, AdminUser user, bool complete)
{
    var claims = new[] { new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
        new Claim(ClaimTypes.Name, user.Name), new Claim(ClaimTypes.Email, user.Email),
        new Claim("mfa", complete ? "complete" : "pending"),
        new Claim(ClaimTypes.Role, complete ? "Admin" : "MfaPending") };
    return context.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
        new AuthenticationProperties { ExpiresUtc = DateTimeOffset.UtcNow.Add(complete ? TimeSpan.FromHours(2) : TimeSpan.FromMinutes(10)) });
}

static bool IsLocalOwnerSetupRequest(HttpContext context) =>
    context.Connection.RemoteIpAddress is { } ip && System.Net.IPAddress.IsLoopback(ip)
    && context.Request.Host.Host is ("localhost" or "127.0.0.1");

static async Task<((string Value, string Label)[] Slots, string ClosedDay)> BookingRules(SiteRepository site, CancellationToken cancellationToken)
{
    var content = (await site.ListContentAsync(cancellationToken)).ToDictionary(field => field.Key, field => field.Value);
    return (ContactRequestService.Slots(TimeOnly.ParseExact(content["booking.first"], "HH:mm"), TimeOnly.ParseExact(content["booking.last"], "HH:mm")),
        content.GetValueOrDefault("booking.closed", ""));
}

static DateOnly IndiaToday() => DateOnly.FromDateTime(
    TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Asia/Kolkata"));

static string? ValidateOffer(AdminOfferInput input)
{
    if (input.Title?.Trim().Length is not (>= 2 and <= 120)) return "Title must have 2 to 120 characters.";
    if (input.Eyebrow?.Trim().Length is not (>= 2 and <= 80)) return "Short label must have 2 to 80 characters.";
    if (input.Description?.Trim().Length is not (>= 5 and <= 500)) return "Details must have 5 to 500 characters.";
    if (input.StartsOn > input.EndsOn) return "Start date must be on or before end date.";
    if (input.IsActive is null) return "Choose whether the offer is active.";
    if (input.SortOrder is null or < 0 or > 10000) return "Display order must be between 0 and 10000.";
    return null;
}

static BeautyOffer ToOffer(string id, AdminOfferInput input) => new(id, input.Title!.Trim(), input.Eyebrow!.Trim(),
    input.Description!.Trim(), input.ImageKey!, input.StartsOn, input.EndsOn, input.IsActive!.Value,
    input.SortOrder!.Value, DateTime.UtcNow);

public sealed record AdminCredentials(string? Name, string? Email, string? Password);
public sealed record AdminCodeInput(string? Code);
public sealed record AdminRequestUpdate(string? Status, string? InternalNotes, DateOnly? ConfirmedDate, TimeOnly? ConfirmedTime);
public sealed record AdminOfferInput(string? Title, string? Eyebrow, string? Description, string? ImageKey,
    DateOnly? StartsOn, DateOnly? EndsOn, bool? IsActive, int? SortOrder);

