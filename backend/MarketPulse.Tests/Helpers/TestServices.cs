using MarketPulse.Api.Jobs;
using MarketPulse.Api.Scoring;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Tests.Helpers;

public static class TestServices
{
    // Registers the same pipeline classes the real app uses, with the free scorer.
    public static void AddPipeline(IServiceCollection services)
    {
        services.Configure<ScoringOptions>(_ => { });
        services.AddSingleton<IHeadlineScorer, KeywordHeadlineScorer>();
        services.AddSingleton<ISummaryWriter, TemplateSummaryWriter>();
        services.AddScoped<MarketRefreshService>();
        services.AddScoped<ScoringService>();
        services.AddScoped<SummaryService>();
        services.AddScoped<TickerPipeline>();
    }
}
