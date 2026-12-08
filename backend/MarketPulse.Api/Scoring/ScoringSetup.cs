using Anthropic;

namespace MarketPulse.Api.Scoring;

public static class ScoringSetup
{
    // Uses Claude when an Anthropic key is configured, otherwise the free keyword scorer.
    public static IServiceCollection AddScoring(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ScoringOptions>(config.GetSection(ScoringOptions.SectionName));
        services.AddScoped<ScoringService>();
        services.AddScoped<SummaryService>();

        string? apiKey = config["Anthropic:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            services.AddSingleton<IHeadlineScorer, KeywordHeadlineScorer>();
            services.AddSingleton<ISummaryWriter, TemplateSummaryWriter>();
            return services;
        }

        services.AddSingleton<IAnthropicClient>(new AnthropicClient { ApiKey = apiKey });
        services.AddSingleton<IHeadlineScorer, ClaudeHeadlineScorer>();
        services.AddSingleton<ISummaryWriter, ClaudeSummaryWriter>();
        return services;
    }

    public static bool UsesClaude(IConfiguration config) => !string.IsNullOrWhiteSpace(config["Anthropic:ApiKey"]);
}
