using MarketPulse.Api.Demo;
using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Alerts;

// Turns new signals into alerts for every user watching that ticker.
// Alerts always show in the app. Email is sent too when SMTP is set up.
public class AlertService(
    AppDbContext db,
    IAlertEmailSender email,
    IOptions<AlertOptions> options,
    TimeProvider clock,
    ILogger<AlertService> logger)
{
    public async Task<int> CreateAlertsAsync(IReadOnlyList<Signal> signals, CancellationToken cancellationToken = default)
    {
        DateTime now = clock.GetUtcNow().UtcDateTime;
        DateOnly oldestAllowed = DateOnly.FromDateTime(now).AddDays(-options.Value.MaxSignalAgeDays);
        int created = 0;

        foreach (Signal signal in signals.Where(s => s.Date >= oldestAllowed))
        {
            var watchers = await db.WatchlistItems
                .Where(w => w.Symbol == signal.Symbol)
                .Join(db.Users, w => w.UserId, u => u.Id, (w, u) => new { u.Id, u.Email })
                .ToListAsync(cancellationToken);

            foreach (var user in watchers)
            {
                var alert = new Alert { UserId = user.Id, Signal = signal, CreatedAtUtc = now };
                db.Alerts.Add(alert);
                created++;

                // Demo accounts use made-up addresses, so never email them.
                if (options.Value.EmailEnabled && !string.IsNullOrWhiteSpace(user.Email) && !DemoService.IsDemoEmail(user.Email))
                {
                    alert.EmailSent = await TrySendEmailAsync(user.Email, signal, cancellationToken);
                }
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return created;
    }

    private async Task<bool> TrySendEmailAsync(string address, Signal signal, CancellationToken cancellationToken)
    {
        try
        {
            string subject = $"MarketPulse alert: {signal.Symbol} {signal.Type}";
            string body = $"{signal.Symbol} on {signal.Date:yyyy-MM-dd}\n\n{signal.Message}\n\n" +
                          "For learning and demo use. Not financial advice.";
            await email.SendAsync(address, subject, body, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // A failed email should not stop the in-app alert from being saved.
            logger.LogWarning("Alert email failed for {Symbol}: {Message}", signal.Symbol, ex.Message);
            return false;
        }
    }
}
