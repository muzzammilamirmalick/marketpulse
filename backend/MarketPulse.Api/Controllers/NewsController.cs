using MarketPulse.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stocks/{symbol}/news")]
public class NewsController(AppDbContext db) : ControllerBase
{
    private const int MaxItems = 50;

    // Latest headlines, or every headline for one day when a date is given (used when a chart day is clicked).
    [HttpGet]
    public async Task<List<NewsEntry>> Get(string symbol, DateOnly? date = null, CancellationToken cancellationToken = default)
    {
        var query = db.Articles.Where(a => a.Symbol == symbol.ToUpperInvariant());

        if (date is not null)
        {
            DateTime start = date.Value.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            query = query.Where(a => a.PublishedAtUtc >= start && a.PublishedAtUtc < start.AddDays(1));
        }

        return await query
            .OrderByDescending(a => a.PublishedAtUtc)
            .Take(MaxItems)
            .Select(a => new NewsEntry(
                a.Id,
                a.Headline,
                a.Source,
                a.Url,
                a.PublishedAtUtc,
                a.HeadlineScore == null ? null : a.HeadlineScore.Score,
                a.HeadlineScore == null ? null : a.HeadlineScore.Reason,
                a.HeadlineScore == null ? null : a.HeadlineScore.ScoredBy))
            .ToListAsync(cancellationToken);
    }
}
