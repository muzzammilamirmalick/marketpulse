using MarketPulse.Api.Alerts;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Signals;
using Microsoft.Extensions.DependencyInjection;
using Moq;

namespace MarketPulse.Tests.Helpers;

public static class TestServices
{
    // Registers the same pipeline classes the real app uses, with the free scorer and no email.
    public static void AddPipeline(IServiceCollection services)
    {
        services.Configure<ScoringOptions>(_ => { });
        services.Configure<AlertOptions>(_ => { });
        services.AddSingleton<IHeadlineScorer, KeywordHeadlineScorer>();
        services.AddSingleton<ISummaryWriter, TemplateSummaryWriter>();
        services.AddSingleton(new Mock<IAlertEmailSender>().Object);
        services.AddScoped<MarketRefreshService>();
        services.AddScoped<ScoringService>();
        services.AddScoped<SummaryService>();
        services.AddScoped<SignalService>();
        services.AddScoped<AlertService>();
        services.AddScoped<TickerPipeline>();
    }
}
