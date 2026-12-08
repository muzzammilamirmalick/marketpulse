using Anthropic;

namespace MarketPulse.Api.Scoring;

public static class ScoringSetup
{
    public static IServiceCollection AddScoring(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<ScoringOptions>(config.GetSection(ScoringOptions.SectionName));
        var options = config.GetSection(ScoringOptions.SectionName).Get<ScoringOptions>() ?? new ScoringOptions();

        services.AddScoped<ScoringService>();
        services.AddScoped<SummaryService>();

        services.AddSingleton(sp => new AiBudget(options.MaxAiCallsPerHour, sp.GetRequiredService<TimeProvider>()));
        services.AddSingleton(new SavedSampleScores());
        services.AddSingleton<KeywordHeadlineScorer>();
        services.AddSingleton<TemplateSummaryWriter>();

        // The key is read on the server only. The browser never sees it.
        string? apiKey = config["Anthropic:ApiKey"];
        bool hasKey = !string.IsNullOrWhiteSpace(apiKey);
        if (hasKey)
        {
            services.AddSingleton<IAnthropicClient>(new AnthropicClient { ApiKey = apiKey });
            services.AddSingleton<ClaudeHeadlineScorer>();
            services.AddSingleton<ClaudeSummaryWriter>();
        }

        // Without a key, the Claude parts are null and the fallbacks do all the work.
        services.AddSingleton<IHeadlineScorer>(sp => new FallbackScorer(
            hasKey ? sp.GetRequiredService<ClaudeHeadlineScorer>() : null,
            sp.GetRequiredService<AiBudget>(),
            sp.GetRequiredService<SavedSampleScores>(),
            sp.GetRequiredService<KeywordHeadlineScorer>(),
            sp.GetRequiredService<ILogger<FallbackScorer>>()));

        services.AddSingleton<ISummaryWriter>(sp => new FallbackSummaryWriter(
            hasKey ? sp.GetRequiredService<ClaudeSummaryWriter>() : null,
            sp.GetRequiredService<AiBudget>(),
            sp.GetRequiredService<TemplateSummaryWriter>(),
            sp.GetRequiredService<ILogger<FallbackSummaryWriter>>()));

        return services;
    }
}
