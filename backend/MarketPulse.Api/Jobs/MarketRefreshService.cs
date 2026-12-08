using MarketPulse.Api.Data;
using MarketPulse.Api.Sources;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Jobs;

// Does the real work for one ticker: fetch prices and news, then save what is new.
// Kept separate from the BackgroundService so it is easy to test.
public class MarketRefreshService(
    AppDbContext db,
    IMarketDataSource marketData,
    INewsSource newsSource,
    TimeProvider clock,
    ILogger<MarketRefreshService> logger)
{
    public async Task RefreshAsync(string symbol, CancellationToken cancellationToken = default)
    {
        Stock stock = await GetOrCreateStockAsync(symbol, cancellationToken);
        try
        {
            await SavePricesAsync(stock, cancellationToken);
            await SaveNewsAsync(stock, cancellationToken);
            stock.LastError = null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Only the message is stored and logged. Exceptions here never contain the API key.
            logger.LogError("Refresh failed for {Symbol}: {Message}", symbol, ex.Message);
            stock.LastError = "Could not reach the data provider. Showing the last saved data.";
        }
        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task<Stock> GetOrCreateStockAsync(string symbol, CancellationToken cancellationToken)
    {
        Stock? stock = await db.Stocks.FindAsync([symbol], cancellationToken);
        if (stock is null)
        {
            stock = new Stock { Symbol = symbol, Name = symbol };
            db.Stocks.Add(stock);
        }
        return stock;
    }

    private async Task SavePricesAsync(Stock stock, CancellationToken cancellationToken)
    {
        IReadOnlyList<PricePoint> points = await marketData.GetDailyClosesAsync(stock.Symbol, cancellationToken);

        Dictionary<DateOnly, DailyPrice> existing = await db.DailyPrices
            .Where(p => p.Symbol == stock.Symbol)
            .ToDictionaryAsync(p => p.Date, cancellationToken);

        foreach (PricePoint point in points)
        {
            // The latest day can change during trading hours, so update it if we already have it.
            if (existing.TryGetValue(point.Date, out DailyPrice? row))
            {
                row.Close = point.Close;
            }
            else
            {
                db.DailyPrices.Add(new DailyPrice { Symbol = stock.Symbol, Date = point.Date, Close = point.Close });
            }
        }

        stock.PricesUpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
    }

    private async Task SaveNewsAsync(Stock stock, CancellationToken cancellationToken)
    {
        IReadOnlyList<NewsItem> items = await newsSource.GetNewsAsync(stock.Symbol, cancellationToken);

        HashSet<string> knownUrls = (await db.Articles
            .Where(a => a.Symbol == stock.Symbol)
            .Select(a => a.Url)
            .ToListAsync(cancellationToken)).ToHashSet();

        foreach (NewsItem item in items)
        {
            // Add returns false when the URL is already known, which also skips repeats inside one batch.
            if (!knownUrls.Add(item.Url))
            {
                continue;
            }

            db.Articles.Add(new Article
            {
                Symbol = stock.Symbol,
                Headline = item.Headline,
                Source = item.Source,
                Url = item.Url,
                PublishedAtUtc = item.PublishedAtUtc,
            });
        }

        stock.NewsUpdatedAtUtc = clock.GetUtcNow().UtcDateTime;
    }
}
