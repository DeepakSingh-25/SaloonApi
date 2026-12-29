using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;

namespace Beauty.Persistence;

public sealed record BeautyProduct(string Id, string Name, string Category, string Size, decimal Price,
    string Description, string ImageKey, bool IsAvailable, int SortOrder);
public sealed record GalleryPhoto(string Id, string Title, string Category, string ImageAlt, string ImageKey,
    bool IsTall, bool IsVisible, int SortOrder);
public sealed record ContentField(string Key, string Page, string Section, string Label, string Kind,
    int MaxLength, bool IsRequired, string Value);
public sealed record Subscriber(string Email, DateTime CreatedAtUtc);
public sealed record SiteImage(string ContentType, byte[] Data);

/// <summary>Products, gallery photos, uploaded images and website text.</summary>
public sealed class SiteRepository(IConfiguration configuration)
{
    public Task<List<BeautyProduct>> ListProductsAsync(bool includeHidden, CancellationToken cancellationToken) =>
        QueryAsync("""
            SELECT Id, Name, Category, Size, Price, Description, ImageKey, IsAvailable, SortOrder
            FROM dbo.BeautyProducts WHERE @All = 1 OR IsAvailable = 1 ORDER BY SortOrder, Id
            """, command => command.Parameters.Add("@All", SqlDbType.Bit).Value = includeHidden,
            reader => new BeautyProduct(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetDecimal(4), reader.GetString(5), reader.GetString(6), reader.GetBoolean(7), reader.GetInt32(8)),
            cancellationToken);

    public Task<int> CreateProductAsync(BeautyProduct item, CancellationToken cancellationToken) => ExecuteAsync("""
        INSERT dbo.BeautyProducts (Id, Name, Category, Size, Price, Description, ImageKey, IsAvailable, SortOrder)
        VALUES (@Id, @Name, @Category, @Size, @Price, @Description, @ImageKey, @IsAvailable, @SortOrder)
        """, command => Bind(command, item), cancellationToken);

    public async Task<bool> UpdateProductAsync(BeautyProduct item, CancellationToken cancellationToken) => await ExecuteAsync("""
        UPDATE dbo.BeautyProducts SET Name = @Name, Category = @Category, Size = @Size, Price = @Price,
            Description = @Description, ImageKey = @ImageKey, IsAvailable = @IsAvailable, SortOrder = @SortOrder,
            UpdatedAtUtc = SYSUTCDATETIME()
        WHERE Id = @Id
        """, command => Bind(command, item), cancellationToken) == 1;

    public async Task<bool> DeleteProductAsync(string id, CancellationToken cancellationToken) =>
        await ExecuteAsync("DELETE dbo.BeautyProducts WHERE Id = @Id", command => Id(command, id), cancellationToken) == 1;

    public Task<List<GalleryPhoto>> ListPhotosAsync(bool includeHidden, CancellationToken cancellationToken) =>
        QueryAsync("""
            SELECT Id, Title, Category, ImageAlt, ImageKey, IsTall, IsVisible, SortOrder
            FROM dbo.GalleryPhotos WHERE @All = 1 OR IsVisible = 1 ORDER BY SortOrder, Id
            """, command => command.Parameters.Add("@All", SqlDbType.Bit).Value = includeHidden,
            reader => new GalleryPhoto(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetBoolean(5), reader.GetBoolean(6), reader.GetInt32(7)),
            cancellationToken);

    public Task<int> CreatePhotoAsync(GalleryPhoto item, CancellationToken cancellationToken) => ExecuteAsync("""
        INSERT dbo.GalleryPhotos (Id, Title, Category, ImageAlt, ImageKey, IsTall, IsVisible, SortOrder)
        VALUES (@Id, @Title, @Category, @ImageAlt, @ImageKey, @IsTall, @IsVisible, @SortOrder)
        """, command => Bind(command, item), cancellationToken);

    public async Task<bool> UpdatePhotoAsync(GalleryPhoto item, CancellationToken cancellationToken) => await ExecuteAsync("""
        UPDATE dbo.GalleryPhotos SET Title = @Title, Category = @Category, ImageAlt = @ImageAlt, ImageKey = @ImageKey,
            IsTall = @IsTall, IsVisible = @IsVisible, SortOrder = @SortOrder, UpdatedAtUtc = SYSUTCDATETIME()
        WHERE Id = @Id
        """, command => Bind(command, item), cancellationToken) == 1;

    public async Task<bool> DeletePhotoAsync(string id, CancellationToken cancellationToken) =>
        await ExecuteAsync("DELETE dbo.GalleryPhotos WHERE Id = @Id", command => Id(command, id), cancellationToken) == 1;

    public Task<List<string>> ListImagesAsync(CancellationToken cancellationToken) =>
        QueryAsync("SELECT Name FROM dbo.SiteImages ORDER BY CreatedAtUtc DESC, Name", _ => { },
            reader => reader.GetString(0), cancellationToken);

    public async Task<bool> ImageExistsAsync(string name, CancellationToken cancellationToken) =>
        (await QueryAsync("SELECT Name FROM dbo.SiteImages WHERE Name = @Name",
            command => command.Parameters.Add("@Name", SqlDbType.VarChar, 40).Value = name,
            reader => reader.GetString(0), cancellationToken)).Count == 1;

    public async Task<SiteImage?> GetImageAsync(string name, CancellationToken cancellationToken) =>
        (await QueryAsync("SELECT ContentType, Data FROM dbo.SiteImages WHERE Name = @Name",
            command => command.Parameters.Add("@Name", SqlDbType.VarChar, 40).Value = name,
            reader => new SiteImage(reader.GetString(0), (byte[])reader[1]), cancellationToken)).FirstOrDefault();

    public Task<int> SaveImageAsync(string name, string contentType, byte[] data, CancellationToken cancellationToken) =>
        ExecuteAsync("INSERT dbo.SiteImages (Name, ContentType, Data) VALUES (@Name, @ContentType, @Data)", command =>
        {
            command.Parameters.Add("@Name", SqlDbType.VarChar, 40).Value = name;
            command.Parameters.Add("@ContentType", SqlDbType.VarChar, 20).Value = contentType;
            command.Parameters.Add("@Data", SqlDbType.VarBinary, -1).Value = data;
        }, cancellationToken);

    public Task<List<ContentField>> ListContentAsync(CancellationToken cancellationToken) =>
        QueryAsync("""
            SELECT ContentKey, Page, Section, Label, Kind, MaxLength, IsRequired, Value
            FROM dbo.SiteContent ORDER BY SortOrder, ContentKey
            """, _ => { },
            reader => new ContentField(reader.GetString(0), reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetInt32(5), reader.GetBoolean(6), reader.GetString(7)), cancellationToken);

    public async Task SaveContentAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
        foreach (var (key, value) in values)
        {
            await using var command = new SqlCommand(
                "UPDATE dbo.SiteContent SET Value = @Value, UpdatedAtUtc = SYSUTCDATETIME() WHERE ContentKey = @Key", connection, transaction);
            command.Parameters.Add("@Key", SqlDbType.VarChar, 60).Value = key;
            command.Parameters.Add("@Value", SqlDbType.NVarChar, 2000).Value = value;
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Deletes an uploaded image unless something on the site still uses it.</summary>
    public async Task<bool> DeleteUnusedImageAsync(string name, CancellationToken cancellationToken) => await ExecuteAsync("""
        DELETE dbo.SiteImages WHERE Name = @Name
            AND NOT EXISTS (SELECT 1 FROM dbo.BeautyServices WHERE ImageKey = @Name)
            AND NOT EXISTS (SELECT 1 FROM dbo.BeautyProducts WHERE ImageKey = @Name)
            AND NOT EXISTS (SELECT 1 FROM dbo.GalleryPhotos WHERE ImageKey = @Name)
            AND NOT EXISTS (SELECT 1 FROM dbo.BeautyOffers WHERE ImageKey = @Name)
            AND NOT EXISTS (SELECT 1 FROM dbo.SiteContent WHERE Kind = 'image' AND Value = @Name)
        """, command => command.Parameters.Add("@Name", SqlDbType.VarChar, 40).Value = name, cancellationToken) == 1;

    public Task<List<Subscriber>> ListSubscribersAsync(CancellationToken cancellationToken) =>
        QueryAsync("SELECT Email, CreatedAtUtc FROM dbo.NewsletterSubscribers ORDER BY CreatedAtUtc DESC, Email", _ => { },
            reader => new Subscriber(reader.GetString(0), DateTime.SpecifyKind(reader.GetDateTime(1), DateTimeKind.Utc)), cancellationToken);

    /// <summary>Adding an address that is already on the list changes nothing.</summary>
    public Task<int> AddSubscriberAsync(string email, CancellationToken cancellationToken) => ExecuteAsync("""
        INSERT dbo.NewsletterSubscribers (Email)
        SELECT @Email WHERE NOT EXISTS (SELECT 1 FROM dbo.NewsletterSubscribers WITH (UPDLOCK, SERIALIZABLE) WHERE Email = @Email)
        """, command => command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email, cancellationToken);

    public async Task<bool> DeleteSubscriberAsync(string email, CancellationToken cancellationToken) =>
        await ExecuteAsync("DELETE dbo.NewsletterSubscribers WHERE Email = @Email",
            command => command.Parameters.Add("@Email", SqlDbType.NVarChar, 254).Value = email, cancellationToken) == 1;

    private static void Id(SqlCommand command, string id) => command.Parameters.Add("@Id", SqlDbType.VarChar, 80).Value = id;

    private static void Bind(SqlCommand command, BeautyProduct item)
    {
        Id(command, item.Id);
        command.Parameters.Add("@Name", SqlDbType.NVarChar, 120).Value = item.Name;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 40).Value = item.Category;
        command.Parameters.Add("@Size", SqlDbType.NVarChar, 40).Value = item.Size;
        var price = command.Parameters.Add("@Price", SqlDbType.Decimal);
        price.Precision = 10;
        price.Scale = 2;
        price.Value = item.Price;
        command.Parameters.Add("@Description", SqlDbType.NVarChar, 500).Value = item.Description;
        command.Parameters.Add("@ImageKey", SqlDbType.VarChar, 40).Value = item.ImageKey;
        command.Parameters.Add("@IsAvailable", SqlDbType.Bit).Value = item.IsAvailable;
        command.Parameters.Add("@SortOrder", SqlDbType.Int).Value = item.SortOrder;
    }

    private static void Bind(SqlCommand command, GalleryPhoto item)
    {
        Id(command, item.Id);
        command.Parameters.Add("@Title", SqlDbType.NVarChar, 120).Value = item.Title;
        command.Parameters.Add("@Category", SqlDbType.NVarChar, 40).Value = item.Category;
        command.Parameters.Add("@ImageAlt", SqlDbType.NVarChar, 200).Value = item.ImageAlt;
        command.Parameters.Add("@ImageKey", SqlDbType.VarChar, 40).Value = item.ImageKey;
        command.Parameters.Add("@IsTall", SqlDbType.Bit).Value = item.IsTall;
        command.Parameters.Add("@IsVisible", SqlDbType.Bit).Value = item.IsVisible;
        command.Parameters.Add("@SortOrder", SqlDbType.Int).Value = item.SortOrder;
    }

    private async Task<List<T>> QueryAsync<T>(string sql, Action<SqlCommand> bind, Func<SqlDataReader, T> read, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        bind(command);
        var items = new List<T>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken)) items.Add(read(reader));
        return items;
    }

    private async Task<int> ExecuteAsync(string sql, Action<SqlCommand> bind, CancellationToken cancellationToken)
    {
        await using var connection = SaloonDatabase.Create(configuration);
        await connection.OpenAsync(cancellationToken);
        await using var command = new SqlCommand(sql, connection);
        bind(command);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
