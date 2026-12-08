namespace MarketPulse.Api.Sources;

// Plain records that every data source returns, so the rest of the app
// never needs to know which provider the data came from.

public record TickerInfo(string Symbol, string Name);

public record PricePoint(DateOnly Date, decimal Close);

public record NewsItem(string Ticker, string Headline, string Source, string Url, DateTime PublishedAtUtc);
