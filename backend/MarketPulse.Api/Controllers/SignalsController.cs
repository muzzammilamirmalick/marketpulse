using MarketPulse.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/stocks/{symbol}/signals")]
public class SignalsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet]
    public Task<List<SignalEntry>> Get(string symbol, CancellationToken cancellationToken)
    {
        DateOnly since = DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime).AddDays(-30);

        return db.Signals
            .Where(s => s.Symbol == symbol.ToUpperInvariant() && s.Date >= since)
            .OrderByDescending(s => s.Date)
            .Select(s => new SignalEntry(s.Id, s.Date, s.Type, s.Message, s.Value, s.Baseline, s.Threshold))
            .ToListAsync(cancellationToken);
    }
}
