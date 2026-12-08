using System.Security.Claims;
using System.Text.RegularExpressions;
using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Security;
using MarketPulse.Api.Sources;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/watchlist")]
public partial class WatchlistController(
    AppDbContext db,
    IMarketDataSource marketData,
    RefreshQueue refreshQueue,
    TimeProvider clock) : ControllerBase
{
    private const int MaxTickersPerUser = 20;

    // Letters, plus dots and dashes for symbols like ABC.B. Checked before we call the provider.
    [GeneratedRegex("^[A-Z][A-Z.-]{0,9}$")]
    private static partial Regex SymbolPattern();

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<List<WatchlistEntry>> Get(CancellationToken cancellationToken)
    {
        List<string> symbols = await db.WatchlistItems
            .Where(w => w.UserId == UserId)
            .OrderBy(w => w.AddedAtUtc)
            .Select(w => w.Symbol)
            .ToListAsync(cancellationToken);

        var entries = new List<WatchlistEntry>();
        foreach (string symbol in symbols)
        {
            entries.Add(await BuildEntryAsync(symbol, cancellationToken));
        }
        return entries;
    }

    [HttpPost]
    [EnableRateLimiting(RateLimitSetup.WatchlistAddPolicy)]
    public async Task<IActionResult> Add(AddTickerRequest request, CancellationToken cancellationToken)
    {
        string symbol = (request.Symbol ?? "").Trim().ToUpperInvariant();
        if (!SymbolPattern().IsMatch(symbol))
        {
            return Problem("Enter a ticker symbol like ZPHR.", statusCode: 400);
        }

        List<string> current = await db.WatchlistItems.Where(w => w.UserId == UserId).Select(w => w.Symbol).ToListAsync(cancellationToken);
        if (current.Contains(symbol))
        {
            return Problem($"{symbol} is already on your watchlist.", statusCode: 409);
        }
        if (current.Count >= MaxTickersPerUser)
        {
            return Problem($"You can watch up to {MaxTickersPerUser} tickers.", statusCode: 400);
        }

        TickerInfo? ticker = await marketData.FindTickerAsync(symbol, cancellationToken);
        if (ticker is null)
        {
            return Problem($"We could not find a ticker called {symbol}.", statusCode: 404);
        }

        await SaveStockNameAsync(ticker, cancellationToken);
        db.WatchlistItems.Add(new WatchlistItem { UserId = UserId, Symbol = ticker.Symbol, AddedAtUtc = clock.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync(cancellationToken);

        // Ask the background job to fetch this ticker now instead of waiting for the next scheduled run.
        refreshQueue.Enqueue(ticker.Symbol);

        return Created($"/api/watchlist/{ticker.Symbol}", await BuildEntryAsync(ticker.Symbol, cancellationToken));
    }

    [HttpDelete("{symbol}")]
    public async Task<IActionResult> Remove(string symbol, CancellationToken cancellationToken)
    {
        WatchlistItem? item = await db.WatchlistItems
            .FirstOrDefaultAsync(w => w.UserId == UserId && w.Symbol == symbol.ToUpperInvariant(), cancellationToken);
        if (item is null)
        {
            return NotFound();
        }

        db.WatchlistItems.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private async Task SaveStockNameAsync(TickerInfo ticker, CancellationToken cancellationToken)
    {
        Stock? stock = await db.Stocks.FindAsync([ticker.Symbol], cancellationToken);
        if (stock is null)
        {
            db.Stocks.Add(new Stock { Symbol = ticker.Symbol, Name = ticker.Name });
        }
        else
        {
            stock.Name = ticker.Name;
        }
    }

    private async Task<WatchlistEntry> BuildEntryAsync(string symbol, CancellationToken cancellationToken)
    {
        Stock? stock = await db.Stocks.FindAsync([symbol], cancellationToken);
        List<decimal> lastTwo = await db.DailyPrices
            .Where(p => p.Symbol == symbol)
            .OrderByDescending(p => p.Date)
            .Select(p => p.Close)
            .Take(2)
            .ToListAsync(cancellationToken);

        double? change = lastTwo.Count == 2 && lastTwo[1] != 0
            ? Math.Round((double)((lastTwo[0] - lastTwo[1]) / lastTwo[1] * 100), 2)
            : null;

        double? sentiment = await db.DailySummaries
            .Where(s => s.Symbol == symbol)
            .OrderByDescending(s => s.Date)
            .Select(s => (double?)s.AverageScore)
            .FirstOrDefaultAsync(cancellationToken);

        return new WatchlistEntry(
            symbol,
            stock?.Name ?? symbol,
            lastTwo.Count > 0 ? lastTwo[0] : null,
            change,
            sentiment,
            stock?.PricesUpdatedAtUtc,
            stock?.NewsUpdatedAtUtc,
            stock?.LastError);
    }
}
