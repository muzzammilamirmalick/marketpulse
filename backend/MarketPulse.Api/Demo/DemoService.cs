using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Sources;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Demo;

// Runs the "Try the demo" feature.
// Every click creates a fresh demo account, so one visitor's changes never spoil the demo for the next.
// A hidden showcase account watches every starter ticker, so the background job keeps their data fresh.
public class DemoService(
    AppDbContext db,
    RefreshQueue refreshQueue,
    IOptions<DemoOptions> demoOptions,
    IOptions<MarketDataOptions> marketOptions,
    TimeProvider clock)
{
    // ".invalid" is a reserved domain, so these addresses can never receive real email.
    public const string EmailDomain = "demo.marketpulse.invalid";
    public const string ShowcaseEmail = "showcase@" + EmailDomain;

    // The demo needs the sample tickers, so it only runs on sample data.
    public bool IsAvailable => demoOptions.Value.Enabled && marketOptions.Value.UseFakeData;

    public static bool IsDemoEmail(string? email) =>
        email is not null && email.EndsWith("@" + EmailDomain, StringComparison.OrdinalIgnoreCase);

    public async Task EnsureShowcaseAsync(CancellationToken cancellationToken = default)
    {
        if (!IsAvailable)
        {
            return;
        }

        AppUser? showcase = await db.Users.FirstOrDefaultAsync(u => u.Email == ShowcaseEmail, cancellationToken);
        if (showcase is null)
        {
            showcase = NewDemoUser(ShowcaseEmail);
            db.Users.Add(showcase);
            AddStarterWatchlist(showcase.Id);
            await db.SaveChangesAsync(cancellationToken);
        }

        // Fetch the starter tickers now instead of waiting for the hourly run.
        foreach (string symbol in DemoOptions.StarterTickers)
        {
            refreshQueue.Enqueue(symbol);
        }
    }

    public async Task<AppUser> CreateVisitorAsync(CancellationToken cancellationToken = default)
    {
        string shortId = Guid.NewGuid().ToString("N")[..12];
        string email = $"visitor-{shortId}@{EmailDomain}";
        AppUser visitor = NewDemoUser(email);
        db.Users.Add(visitor);
        AddStarterWatchlist(visitor.Id);
        await AddStarterAlertsAsync(visitor.Id, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return visitor;
    }

    // Deletes demo visitors created before the cutoff, with their watchlists and alerts.
    public async Task<int> DeleteVisitorsCreatedBeforeAsync(DateTime cutoffUtc, CancellationToken cancellationToken = default)
    {
        List<AppUser> visitors = await db.Users
            .Where(u => u.Email!.EndsWith("@" + EmailDomain) && u.Email != ShowcaseEmail && u.CreatedAtUtc < cutoffUtc)
            .ToListAsync(cancellationToken);

        List<string> ids = visitors.Select(v => v.Id).ToList();
        db.Alerts.RemoveRange(db.Alerts.Where(a => ids.Contains(a.UserId)));
        db.WatchlistItems.RemoveRange(db.WatchlistItems.Where(w => ids.Contains(w.UserId)));
        db.Users.RemoveRange(visitors);
        await db.SaveChangesAsync(cancellationToken);
        return visitors.Count;
    }

    private AppUser NewDemoUser(string email)
    {
        // Demo users are added straight to the table, with no password, so nobody can log in as one with a password.
        // Identity needs the normalized names and a security stamp to sign the user in.
        return new AppUser
        {
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true,
            SecurityStamp = Guid.NewGuid().ToString(),
            CreatedAtUtc = clock.GetUtcNow().UtcDateTime,
        };
    }

    private void AddStarterWatchlist(string userId)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        for (int i = 0; i < DemoOptions.StarterTickers.Length; i++)
        {
            // Space out the times so the watchlist keeps the starter order.
            db.WatchlistItems.Add(new WatchlistItem
            {
                UserId = userId,
                Symbol = DemoOptions.StarterTickers[i],
                AddedAtUtc = now.AddSeconds(i),
            });
        }
    }

    private async Task AddStarterAlertsAsync(string userId, CancellationToken cancellationToken)
    {
        DateOnly since = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-14);
        List<Signal> recent = await db.Signals
            .Where(s => DemoOptions.StarterTickers.Contains(s.Symbol) && s.Date >= since)
            .OrderByDescending(s => s.Date)
            .Take(DemoOptions.StarterAlerts)
            .ToListAsync(cancellationToken);

        foreach (Signal signal in recent)
        {
            db.Alerts.Add(new Alert { UserId = userId, SignalId = signal.Id, CreatedAtUtc = clock.GetUtcNow().UtcDateTime });
        }
    }
}
