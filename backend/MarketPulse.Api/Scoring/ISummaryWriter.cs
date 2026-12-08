namespace MarketPulse.Api.Scoring;

public record ScoredHeadline(string Headline, double Score);

public interface ISummaryWriter
{
    Task<string> WriteAsync(string symbol, IReadOnlyList<ScoredHeadline> headlines, CancellationToken cancellationToken = default);
}
