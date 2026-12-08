using MarketPulse.Api.Analysis;
using MarketPulse.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stocks/{symbol}")]
public class StocksController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    // Price and daily sentiment on the same dates, ready for a two-axis chart.
    [HttpGet("chart")]
    public async Task<ActionResult<List<ChartPoint>>> Chart(string symbol, string range = "3M", CancellationToken cancellationToken = default)
    {
        symbol = symbol.ToUpperInvariant();
        DateOnly from = StartOfRange(range);

        List<DailyClose> closes = await MarketQueries.DailyClosesAsync(db, symbol, from, cancellationToken);
        Dictionary<DateOnly, DailySentiment> sentiment = (await MarketQueries.DailySentimentAsync(db, symbol, from, cancellationToken))
            .ToDictionary(s => s.Date);

        return closes.Select(c =>
        {
            sentiment.TryGetValue(c.Date, out DailySentiment? day);
            return new ChartPoint(c.Date, c.Close, day?.AverageScore, day?.HeadlineCount ?? 0);
        }).ToList();
    }

    // The latest summary, or the one for a given day.
    [HttpGet("summary")]
    public async Task<ActionResult<SummaryEntry>> Summary(string symbol, DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        var query = db.DailySummaries.Where(s => s.Symbol == symbol.ToUpperInvariant());
        if (date is not null)
        {
            query = query.Where(s => s.Date == date);
        }

        DailySummary? summary = await query.OrderByDescending(s => s.Date).FirstOrDefaultAsync(cancellationToken);
        if (summary is null)
        {
            return NotFound();
        }
        return new SummaryEntry(summary.Date, summary.Text, summary.HeadlineCount, summary.AverageScore, summary.UpdatedAtUtc);
    }

    // How often positive news days were followed by a rise, over the last year.
    [HttpGet("correlation")]
    public async Task<CorrelationResult> Correlation(string symbol, CancellationToken cancellationToken = default)
    {
        symbol = symbol.ToUpperInvariant();
        DateOnly from = StartOfRange("1Y");
        List<DailySentiment> sentiment = await MarketQueries.DailySentimentAsync(db, symbol, from, cancellationToken);
        List<DailyClose> closes = await MarketQueries.DailyClosesAsync(db, symbol, from, cancellationToken);
        return CorrelationCalculator.Calculate(sentiment, closes);
    }

    private DateOnly StartOfRange(string range)
    {
        DateOnly today = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        return range.ToUpperInvariant() switch
        {
            "1M" => today.AddMonths(-1),
            "1Y" => today.AddYears(-1),
            _ => today.AddMonths(-3),
        };
    }
}
