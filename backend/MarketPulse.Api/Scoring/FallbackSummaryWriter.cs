namespace MarketPulse.Api.Scoring;

// Uses Claude for daily summaries while the hourly budget lasts, then the fixed-sentence template.
public class FallbackSummaryWriter(
    ISummaryWriter? claude,
    AiBudget budget,
    TemplateSummaryWriter template,
    ILogger<FallbackSummaryWriter> logger) : ISummaryWriter
{
    public async Task<string> WriteAsync(string symbol, IReadOnlyList<ScoredHeadline> headlines, CancellationToken cancellationToken = default)
    {
        if (claude is not null && headlines.Count > 0 && budget.TryUse())
        {
            try
            {
                return await claude.WriteAsync(symbol, headlines, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogWarning("Claude summary failed, using the template: {Message}", ex.Message);
            }
        }

        return await template.WriteAsync(symbol, headlines, cancellationToken);
    }
}
