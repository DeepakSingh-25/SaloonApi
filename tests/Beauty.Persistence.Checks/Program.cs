using Beauty.Domain;
using Beauty.Persistence;
using Microsoft.Extensions.Configuration;
using Npgsql;

var checks = 0;
void Check(bool ok, string message)
{
    if (!ok) throw new InvalidOperationException(message);
    checks++;
}
IConfiguration Config(string connection) => new ConfigurationBuilder()
    .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:Saloon"] = connection }).Build();

foreach (var connection in new[] {
    "Host=other-project.neon.tech;Database=neondb;Username=test",
    $"Host={SaloonDatabase.NeonHost};Database=Document;Username=test",
    "Host=localhost;Port=55439;Database=Document;Username=test",
    "Host=localhost;Port=5432;Database=saloon_test;Username=test" })
{
    try { using var refused = SaloonDatabase.Create(Config(connection)); throw new Exception("Unsafe target accepted"); }
    catch (InvalidOperationException) { checks++; }
}
using (var guarded = SaloonDatabase.Create(Config($"Host={SaloonDatabase.NeonHost};Database=neondb;Username=test;Password=synthetic-not-used;SSL Mode=Disable;Include Error Detail=true")))
{
    var settings = new NpgsqlConnectionStringBuilder(guarded.ConnectionString);
    Check(settings.SslMode == SslMode.VerifyFull && !settings.IncludeErrorDetail, "TLS/privacy guard failed");
}

var readOnly = args.Length == 2 && args[0] == "--read-only";
if (args.Length != 0 && !readOnly) throw new ArgumentException("Use no arguments for isolated tests, or --read-only <local settings path>.");
IConfiguration config = readOnly
    ? new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(args[1])).Build()
    : Config("Host=127.0.0.1;Port=55439;Database=saloon_test;Username=saloon_test;SSL Mode=Disable");
var site = new SiteRepository(config);
var services = new BeautyServiceRepository(config);
var offers = new BeautyOfferRepository(config);
var orders = new ProductOrderRepository(config);
var admin = new AdminRepository(config);
var token = CancellationToken.None;

if (readOnly)
{
    // Every connection made by this test process is read-only, including repositories.
    var b = new NpgsqlConnectionStringBuilder(config.GetConnectionString("Saloon"));
    b.Options = "-c default_transaction_read_only=on";
    config = Config(b.ConnectionString);
    site = new(config); services = new(config); offers = new(config); orders = new(config); admin = new(config);
    Check((await site.ListProductsAsync(true, token)).Count > 0, "No migrated products");
    Check((await services.ListAsync(true, token)).Count > 0, "No migrated services");
    Check((await offers.ListAsync(true, DateOnly.FromDateTime(DateTime.UtcNow), token)).Count > 0, "No migrated offers");
    await site.ListPhotosAsync(true, token);
    Check((await site.ListContentAsync(token)).Count > 0, "No migrated content");
    foreach (var name in await site.ListImagesAsync(token))
        Check((await site.GetImageAsync(name, token))?.Data.Length > 0, "Image retrieval failed");
    await site.ListSubscribersAsync(token);
    Check((await admin.GetRequestsAsync(1, 20, "", token)).Total > 0, "Request query failed");
    Check((await orders.ListAsync(1, 20, "", token)).Items.Any(x => x.Items.Count > 0), "Order JSON query failed");
    await admin.GetRequestsAsync(1, 20, "%_", token);
    await orders.ListAsync(1, 20, "%_", token);
    await using var c = SaloonDatabase.Create(config);
    await c.OpenAsync();
    await using var q = new NpgsqlCommand("SELECT \"Email\" FROM dbo.\"AdminUsers\"", c);
    var email = (string)(await q.ExecuteScalarAsync())!;
    var user = await admin.FindByEmailAsync(email.ToUpperInvariant(), token);
    Check(user is not null && await admin.IsActiveAdminAsync(user.Id, token), "Admin lookup failed");
    await admin.GetMfaStateAsync(user!.Id, token);
    Console.WriteLine($"Neon read-only repository smoke checks passed ({checks} assertions). No writes performed.");
    return;
}

// Write tests are hardwired to the isolated local database, never an environment connection string.
await using var db = SaloonDatabase.Create(config);
await db.OpenAsync();
async Task Execute(string sql, params (string Name, object Value)[] values)
{
    await using var q = new NpgsqlCommand(sql, db);
    foreach (var (name, value) in values) q.Parameters.AddWithValue(name, value);
    await q.ExecuteNonQueryAsync();
}
var suffix = Guid.NewGuid().ToString("N")[..10];
var id = "test-" + suffix;
var now = DateTime.UtcNow;
var date = DateOnly.FromDateTime(now).AddDays(2);
var image = "u-" + suffix;
var bytes = new byte[] { 0, 1, 2, 127, 128, 255 };
await site.SaveImageAsync(image, "image/png", bytes, token);
Check(await site.ImageExistsAsync(image, token), "Image existence");
Check((await site.GetImageAsync(image, token))!.Data.SequenceEqual(bytes), "Binary round trip");

var product = new BeautyProduct(id, "Éclat %_", "Skin", "50ml", 123.45m, "Test", image, true, 10);
await site.CreateProductAsync(product, token);
Check((await site.ListProductsAsync(false, token)).Single(x => x.Id == id).Price == 123.45m, "Product decimal read");
Check(!await site.DeleteUnusedImageAsync(image, token), "Referenced image deletion guard");
Check(await site.UpdateProductAsync(product with { IsAvailable = false }, token), "Product update");
Check(!(await site.ListProductsAsync(false, token)).Any(x => x.Id == id), "Boolean visibility filter");

var service = new BeautyServiceSetting(id, "Treatment", 99.90m, 45, true, "Group", "Face", image,
    "Alt", "Description", "Detail", ["One", "Two"], ["Step"], false, 1, now);
await services.CreateAsync(service, token);
Check(await services.IsAvailableAsync(id, token), "Service availability/count");
Check((await services.ListAsync(true, token)).Single(x => x.Id == id).Benefits.Count == 2, "Service text lists");
Check(await services.UpdateAsync(service with { IsAvailable = false }, token), "Service update");
Check(!await services.IsAvailableAsync(id, token), "Service unavailable");

var offer = new BeautyOffer(id, "Offer", "Save", "Description", image, date, date.AddDays(2), true, 1, now);
var created = await offers.CreateAsync(offer, token);
Check(created.StartsOn == date && created.UpdatedAtUtc.Kind == DateTimeKind.Utc, "Offer RETURNING/date/UTC");
Check(!(await offers.ListAsync(false, date.AddDays(-1), token)).Any(x => x.Id == id), "Future offer excluded");
Check((await offers.ListAsync(false, date, token)).Any(x => x.Id == id), "Active offer included");
Check((await offers.UpdateAsync(offer with { StartsOn = null, EndsOn = null }, token))!.StartsOn is null, "Nullable date update");

var photo = new GalleryPhoto(id, "Photo", "Category", "Alt", image, true, true, 2);
await site.CreatePhotoAsync(photo, token);
Check(await site.UpdatePhotoAsync(photo with { IsVisible = false }, token), "Photo update");
Check(!(await site.ListPhotosAsync(false, token)).Any(x => x.Id == id), "Photo visibility");
await Execute("""
    INSERT INTO dbo."SiteContent" ("ContentKey","Page","Section","Label","Kind","MaxLength","IsRequired","SortOrder","Value")
    VALUES (@key,'test','test','Test','text',100,false,1,'before')
    """, ("key", id));
await site.SaveContentAsync(new Dictionary<string, string> { [id] = "after ✨" }, token);
Check((await site.ListContentAsync(token)).Single(x => x.Key == id).Value == "after ✨", "Content transaction/Unicode");
var emailTest = id + "@example.invalid";
var additions = await Task.WhenAll(site.AddSubscriberAsync(emailTest.ToUpperInvariant(), token), site.AddSubscriberAsync(emailTest, token));
Check(additions.Sum() == 1, "Concurrent case-normalized newsletter insertion");
Check((await site.ListSubscribersAsync(token)).Count(x => x.Email == emailTest) == 1, "Subscriber uniqueness");

var request = new ContactRequest(Guid.NewGuid(), id, "Customer %_", "9876543210", emailTest,
    "consultation", date, new TimeOnly(10, 30), null, now);
await new SqlContactRequestRepository(config).SaveAsync(request, token);
var requests = await admin.GetRequestsAsync(1, 20, id.ToUpperInvariant(), token);
Check(requests.Total == 1 && requests.Items[0].PreferredTime == new TimeOnly(10, 30), "Contact search/time/count");
Check((await admin.GetRequestsAsync(2, 20, id, token)).Items.Count == 0, "Contact pagination");
var updatedRequest = await admin.UpdateRequestAsync(id, "Confirmed", "Test", date, new TimeOnly(11, 0), token);
Check(updatedRequest?.ConfirmedTime == new TimeOnly(11, 0), "Contact nullable time update");
Check((await admin.UpdateRequestAsync(id, "Pending", null, null, null, token))!.ConfirmedDate is null, "Contact clearing nullable fields");

var order = new ProductOrder(Guid.NewGuid(), id, "Customer", "9876543210", emailTest, null, 246.90m,
    [new ProductOrderItem(id, "Éclat %_", "50ml", 123.45m, 2)], now);
await orders.SaveAsync(order, token);
Check(await orders.FindReferenceAsync(order.Id, token) == id, "Order idempotency lookup");
var list = await orders.ListAsync(1, 20, id.ToUpperInvariant(), token);
Check(list.Total == 1 && list.Items[0].Items[0].UnitPrice == 123.45m, "Order JSON/decimal/search");
Check((await orders.ListAsync(2, 20, id, token)).Items.Count == 0, "Order pagination");
Check((await orders.UpdateAsync(id, "Completed", null, token))?.Status == "Completed", "Order status update");
try { await orders.SaveAsync(order, token); throw new Exception("Duplicate order accepted"); }
catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation) { checks++; }
var bad = order with { Id = Guid.NewGuid(), Reference = id + "bad", Items = [order.Items[0] with { Quantity = 0 }] };
try { await orders.SaveAsync(bad, token); throw new Exception("Invalid order accepted"); }
catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.CheckViolation) { checks++; }
Check(await orders.FindReferenceAsync(bad.Id, token) is null, "Order rollback on invalid line");

var adminId = Guid.Parse("7bcd55eb-7058-4391-9a65-8bcdd278da12");
await Execute("""
    INSERT INTO dbo."AdminUsers" ("Id","Name","Email","PasswordHash","PasswordSalt","PasswordIterations","CreatedAtUtc")
    VALUES (@id,'Test Owner','owner@example.invalid',@hash,@salt,210000,clock_timestamp() AT TIME ZONE 'UTC')
    ON CONFLICT ("Id") DO UPDATE SET "TotpSecretProtected"=NULL,"TotpPendingProtected"=NULL,"TotpLastUsedStep"=NULL
    """, ("id", adminId), ("hash", new byte[32]), ("salt", new byte[16]));
Check(await admin.IsActiveAdminAsync(adminId, token), "Admin active count");
Check((await admin.FindByEmailAsync("OWNER@EXAMPLE.INVALID", token))?.Id == adminId, "Case-insensitive owner lookup");
await admin.SavePendingMfaAsync(adminId, bytes, now.AddMinutes(5), token);
Check((await admin.GetMfaStateAsync(adminId, token)).PendingExpiresUtc!.Value.Kind == DateTimeKind.Utc, "MFA expiry mapping");
var hash = Guid.NewGuid().ToByteArray();
Check(await admin.EnableMfaAsync(adminId, bytes, 100, [hash], token), "MFA enable transaction");
Check(!await admin.TryUseTotpStepAsync(adminId, 100, token), "TOTP step replay rejection");
Check(await admin.TryUseTotpStepAsync(adminId, 101, token), "TOTP step advancement");
Check(await admin.TryConsumeRecoveryCodeAsync(adminId, hash, token), "Recovery code consumed");
Check(!await admin.TryConsumeRecoveryCodeAsync(adminId, hash, token), "Recovery code single use");
Check(!await admin.EnableMfaAsync(adminId, bytes, 101, [], token), "MFA duplicate enable rejected");

Check(await offers.DeleteAsync(id, token), "Offer delete");
Check(await services.DeleteAsync(id, token), "Service delete");
Check(await site.DeletePhotoAsync(id, token), "Photo delete");
Check(await site.DeleteProductAsync(id, token), "Product delete");
Check(await site.DeleteUnusedImageAsync(image, token), "Unused image delete");
Check(await site.DeleteSubscriberAsync(emailTest.ToUpperInvariant(), token), "Subscriber case-insensitive delete");
Console.WriteLine($"Isolated PostgreSQL repository checks passed ({checks} assertions).");
