using Microsoft.AspNetCore.Identity;

namespace MarketPulse.Api.Data;

public class AppUser : IdentityUser
{
    public DateTime CreatedAtUtc { get; set; }

    public List<WatchlistItem> Watchlist { get; set; } = [];
}

// One row per ticker a user is watching.
public class WatchlistItem
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public string Symbol { get; set; } = "";
    public DateTime AddedAtUtc { get; set; }
}

// One row per ticker the app knows about, with "last updated" times for the UI.
public class Stock
{
    public string Symbol { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTime? PricesUpdatedAtUtc { get; set; }
    public DateTime? NewsUpdatedAtUtc { get; set; }
    public string? LastError { get; set; }
}

public class DailyPrice
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public DateOnly Date { get; set; }
    public decimal Close { get; set; }
}

public class Article
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public string Headline { get; set; } = "";
    public string Source { get; set; } = "";
    public string Url { get; set; } = "";
    public DateTime PublishedAtUtc { get; set; }

    // Null until the headline has been scored.
    public int? HeadlineScoreId { get; set; }
    public HeadlineScore? HeadlineScore { get; set; }
}

// The score cache. The same headline text is only ever scored once,
// even if it shows up for several tickers or on several days.
public class HeadlineScore
{
    public int Id { get; set; }
    public string HeadlineHash { get; set; } = "";
    public string Headline { get; set; } = "";
    public double Score { get; set; }
    public string Reason { get; set; } = "";
    public string ScoredBy { get; set; } = "";
    public DateTime ScoredAtUtc { get; set; }
}

public class DailySummary
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Text { get; set; } = "";
    public int HeadlineCount { get; set; }
    public double AverageScore { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public class Signal
{
    public int Id { get; set; }
    public string Symbol { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Type { get; set; } = "";
    public string Message { get; set; } = "";

    // The numbers behind the signal, so the UI can explain it.
    public double Value { get; set; }
    public double Baseline { get; set; }
    public double Threshold { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public class Alert
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public int SignalId { get; set; }
    public Signal? Signal { get; set; }
    public bool IsRead { get; set; }
    public bool EmailSent { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
