using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
    public DbSet<Stock> Stocks => Set<Stock>();
    public DbSet<DailyPrice> DailyPrices => Set<DailyPrice>();
    public DbSet<Article> Articles => Set<Article>();
    public DbSet<HeadlineScore> HeadlineScores => Set<HeadlineScore>();
    public DbSet<DailySummary> DailySummaries => Set<DailySummary>();
    public DbSet<Signal> Signals => Set<Signal>();
    public DbSet<Alert> Alerts => Set<Alert>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Unique indexes stop duplicate rows when the background job runs again.
        builder.Entity<WatchlistItem>().HasIndex(w => new { w.UserId, w.Symbol }).IsUnique();
        builder.Entity<WatchlistItem>().Property(w => w.Symbol).HasMaxLength(12);
        builder.Entity<AppUser>().HasMany(u => u.Watchlist).WithOne().HasForeignKey(w => w.UserId);

        builder.Entity<Stock>().HasKey(s => s.Symbol);
        builder.Entity<Stock>().Property(s => s.Symbol).HasMaxLength(12);

        builder.Entity<DailyPrice>().HasIndex(p => new { p.Symbol, p.Date }).IsUnique();
        builder.Entity<DailyPrice>().Property(p => p.Close).HasPrecision(18, 4);

        builder.Entity<Article>().HasIndex(a => new { a.Symbol, a.Url }).IsUnique();
        builder.Entity<Article>().HasIndex(a => new { a.Symbol, a.PublishedAtUtc });

        builder.Entity<HeadlineScore>().HasIndex(h => h.HeadlineHash).IsUnique();

        builder.Entity<DailySummary>().HasIndex(s => new { s.Symbol, s.Date }).IsUnique();

        builder.Entity<Signal>().HasIndex(s => new { s.Symbol, s.Date, s.Type }).IsUnique();

        builder.Entity<Alert>().HasIndex(a => new { a.UserId, a.SignalId }).IsUnique();
    }
}
