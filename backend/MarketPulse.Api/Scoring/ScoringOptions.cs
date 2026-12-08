namespace MarketPulse.Api.Scoring;

public class ScoringOptions
{
    public const string SectionName = "Scoring";

    public string Model { get; set; } = "claude-opus-5-5";

    // Caps how many new headlines one refresh scores for one ticker.
    // Cached headlines do not count, because they cost nothing.
    public int MaxNewHeadlinesPerRun { get; set; } = 40;

    // Caps Claude calls (scores and summaries) for the whole app per hour.
    // After that, saved sample scores and template summaries are used instead.
    public int MaxAiCallsPerHour { get; set; } = 30;

    // How many recent days get a written daily summary.
    public int SummaryDays { get; set; } = 14;
}
