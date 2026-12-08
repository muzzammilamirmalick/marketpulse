using System.Security.Claims;
using MarketPulse.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/alerts")]
public class AlertsController(AppDbContext db) : ControllerBase
{
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public Task<List<AlertEntry>> Get(CancellationToken cancellationToken)
    {
        return db.Alerts
            .Where(a => a.UserId == UserId)
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(50)
            .Select(a => new AlertEntry(a.Id, a.Signal!.Symbol, a.Signal.Date, a.Signal.Type, a.Signal.Message, a.IsRead, a.EmailSent, a.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> MarkAllRead(CancellationToken cancellationToken)
    {
        List<Alert> unread = await db.Alerts.Where(a => a.UserId == UserId && !a.IsRead).ToListAsync(cancellationToken);
        unread.ForEach(a => a.IsRead = true);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
