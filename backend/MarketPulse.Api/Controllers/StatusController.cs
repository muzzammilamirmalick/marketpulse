using MarketPulse.Api.Alerts;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Sources;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Controllers;

// Tells the UI which data source and scorer are active, so demo data is labelled as demo data.
[ApiController]
[Route("api/status")]
public class StatusController(
    IOptions<MarketDataOptions> marketData,
    IHeadlineScorer scorer,
    IOptions<AlertOptions> alerts) : ControllerBase
{
    [HttpGet]
    public StatusEntry Get() => new(
        marketData.Value.UseFakeData ? "Sample data" : "Alpha Vantage",
        scorer is KeywordHeadlineScorer ? "Keyword scorer" : $"Claude ({scorer.Name})",
        alerts.Value.EmailEnabled);
}
