namespace MarketPulse.Api.Controllers;

// The shapes the API sends to and receives from the React app.

public record AddTickerRequest(string Symbol);

public record WatchlistEntry(
    string Symbol,
    string Name,
    decimal? LastClose,
    double? ChangePercent,
    double? LatestSentiment,
    DateTime? PricesUpdatedAtUtc,
    DateTime? NewsUpdatedAtUtc,
    string? LastError);

public record ChartPoint(DateOnly Date, decimal Close, double? Sentiment, int HeadlineCount);

public record NewsEntry(
    int Id,
    string Headline,
    string Source,
    string Url,
    DateTime PublishedAtUtc,
    double? Score,
    string? Reason,
    string? ScoredBy);

public record SummaryEntry(DateOnly Date, string Text, int HeadlineCount, double AverageScore, DateTime UpdatedAtUtc);

public record SignalEntry(int Id, DateOnly Date, string Type, string Message, double Value, double Baseline, double Threshold);

public record AlertEntry(int Id, string Symbol, DateOnly Date, string Type, string Message, bool IsRead, bool EmailSent, DateTime CreatedAtUtc);

public record StatusEntry(string MarketData, string Scoring, bool EmailAlerts, bool DemoEnabled, int? AiCallsLeftThisHour);
