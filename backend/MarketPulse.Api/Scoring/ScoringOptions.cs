namespace MarketPulse.Api.Scoring;

public class ScoringOptions
{
    public const string SectionName = "Scoring";

    public string Model { get; set; } = "claude-opus-5-5";

    // Caps how many paid Claude calls one refresh can make for one ticker.
    // Cached headlines do not count, because they cost nothing.
    public int MaxNewHeadlinesPerRun { get; set; } = 40;

    // How many recent days get a written daily summary.
    public int SummaryDays { get; set; } = 14;
}
