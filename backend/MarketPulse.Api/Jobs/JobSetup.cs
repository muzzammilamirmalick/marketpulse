namespace MarketPulse.Api.Jobs;

public static class JobSetup
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services)
    {
        services.AddSingleton<RefreshQueue>();
        services.AddScoped<MarketRefreshService>();
        services.AddScoped<TickerPipeline>();
        services.AddHostedService<MarketDataWorker>();
        return services;
    }
}
