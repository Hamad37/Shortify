using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Shortify.DAL;
using Shortify.DAL.Entities;

namespace Shortify.IntegrationTests;

public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly DbContextOptions<AppDbContext> options;

    public DatabaseFixture()
    {
        var settings = new ConfigurationBuilder().AddUserSecrets<Program>().Build();
        var connection = settings.GetConnectionString("ShortifyTests")
            ?? throw new InvalidOperationException("Set ConnectionStrings:ShortifyTests in API User Secrets.");
        var target = new SqlConnectionStringBuilder(connection);
        if (target.InitialCatalog != "Shortify_Tests" || target.DataSource != "localhost"
            || !target.IntegratedSecurity || target.AttachDBFilename.Length != 0)
        {
            throw new InvalidOperationException("Tests require localhost, Shortify_Tests and Windows Authentication.");
        }

        options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connection).Options;
    }

    public AppDbContext CreateContext() => new(options);

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition("SQL Server")]
public sealed class SqlServerCollection : ICollectionFixture<DatabaseFixture>;

[Collection("SQL Server")]
public class DatabaseTests(DatabaseFixture fixture)
{
    private static ShortLink NewLink(string code) => new()
    {
        OriginalUrl = "https://example.org/",
        ShortCode = code
    };

    [Fact]
    public async Task Link_and_clicks_round_trip_with_utc_timestamps()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var link = NewLink("T" + Guid.NewGuid().ToString("N")[..12]);
        var expiration = new DateTimeOffset(2035, 6, 1, 12, 30, 0, TimeSpan.FromHours(3));
        link.ExpiresAt = expiration;
        link.IsActive = false;
        link.ClickEvents.Add(new ClickEvent());
        link.ClickEvents.Add(new ClickEvent());
        db.ShortLinks.Add(link);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.ShortLinks.Include(row => row.ClickEvents)
            .SingleAsync(row => row.ShortCode == link.ShortCode);

        Assert.False(saved.IsActive);
        Assert.Equal(expiration, saved.ExpiresAt);
        Assert.Equal(TimeSpan.Zero, saved.ExpiresAt!.Value.Offset);
        Assert.NotEqual(default, saved.CreatedAt);
        Assert.Equal(TimeSpan.Zero, saved.CreatedAt.Offset);
        Assert.Equal(2, saved.ClickEvents.Count);
        Assert.All(saved.ClickEvents, click =>
        {
            Assert.Equal(saved.Id, click.ShortLinkId);
            Assert.NotEqual(default, click.ClickedAt);
            Assert.Equal(TimeSpan.Zero, click.ClickedAt.Offset);
        });
    }

    [Fact]
    public async Task Codes_are_case_sensitive_and_stay_reserved_after_soft_deletion()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        var suffix = Guid.NewGuid().ToString("N")[..12];
        var deleted = NewLink("A" + suffix);
        deleted.DeletedAt = DateTimeOffset.UtcNow;
        db.AddRange(deleted, NewLink("a" + suffix));
        await db.SaveChangesAsync();

        db.Add(NewLink(deleted.ShortCode));
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(2601, Assert.IsType<SqlException>(error.InnerException).Number);
    }

    [Fact]
    public async Task Click_requires_an_existing_link()
    {
        await using var db = fixture.CreateContext();
        await using var transaction = await db.Database.BeginTransactionAsync();
        db.Add(new ClickEvent { ShortLinkId = -1 });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(547, Assert.IsType<SqlException>(error.InnerException).Number);
    }
}
