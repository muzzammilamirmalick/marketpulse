using MarketPulse.Api.Sources.AlphaVantage;
using MarketPulse.Api.Sources.Fake;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Sources;

public static class SourceSetup
{
    // Chooses the fake or real provider from config. Swapping providers only touches this method.
    public static IServiceCollection AddDataSources(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<MarketDataOptions>(config.GetSection(MarketDataOptions.SectionName));
        var options = config.GetSection(MarketDataOptions.SectionName).Get<MarketDataOptions>() ?? new MarketDataOptions();

        services.AddSingleton(TimeProvider.System);

        if (options.UseFakeData)
        {
            services.AddSingleton(sp => new SampleDataStore(sp.GetRequiredService<TimeProvider>()));
            services.AddSingleton<IMarketDataSource, FakeMarketDataSource>();
            services.AddSingleton<INewsSource, FakeNewsSource>();
            return services;
        }

        services.AddSingleton(sp => new ProviderThrottle(
            TimeSpan.FromSeconds(sp.GetRequiredService<IOptions<MarketDataOptions>>().Value.SecondsBetweenCalls),
            sp.GetRequiredService<ILogger<ProviderThrottle>>()));
        // The API key is in the query string, so turn off the default request logging that would print the URL.
        services.AddHttpClient<AlphaVantageClient>().RemoveAllLoggers();
        services.AddTransient<IMarketDataSource, AlphaVantageMarketDataSource>();
        services.AddTransient<INewsSource, AlphaVantageNewsSource>();
        return services;
    }
}
