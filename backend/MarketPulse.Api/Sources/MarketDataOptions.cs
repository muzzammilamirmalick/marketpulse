namespace MarketPulse.Api.Sources;

public class MarketDataOptions
{
    public const string SectionName = "MarketData";

    // "Fake" uses the saved sample data. "AlphaVantage" calls the real API.
    public string Provider { get; set; } = "Fake";

    public string? AlphaVantageApiKey { get; set; }

    // The free Alpha Vantage tier allows 5 calls a minute, so wait 12 seconds between calls.
    public int SecondsBetweenCalls { get; set; } = 12;

    public int RefreshMinutes { get; set; } = 60;

    public bool UseFakeData => !string.Equals(Provider, "AlphaVantage", StringComparison.OrdinalIgnoreCase)
        || string.IsNullOrWhiteSpace(AlphaVantageApiKey);
}
