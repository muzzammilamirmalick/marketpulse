using MarketPulse.Api.Alerts;
using MarketPulse.Api.Demo;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Sources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Controllers;

// Tells the UI which data source and scorer are active, so demo data is labelled as demo data.
// It never returns a key, only whether features are switched on.
[ApiController]
[Route("api/status")]
public class StatusController(
    IOptions<MarketDataOptions> marketData,
    IHeadlineScorer scorer,
    AiBudget budget,
    DemoService demo,
    IOptions<AlertOptions> alerts) : ControllerBase
{
    [HttpGet]
    public StatusEntry Get()
    {
        bool usesClaude = scorer is FallbackScorer fallback && fallback.UsesClaude;
        return new StatusEntry(
            marketData.Value.UseFakeData ? "Sample data" : "Alpha Vantage",
            usesClaude ? $"Claude ({scorer.Name})" : "Saved sample scores",
            alerts.Value.EmailEnabled,
            demo.IsAvailable,
            usesClaude ? budget.Remaining : null);
    }
}
