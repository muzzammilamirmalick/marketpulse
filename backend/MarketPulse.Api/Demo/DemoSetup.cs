namespace MarketPulse.Api.Demo;

public static class DemoSetup
{
    public static IServiceCollection AddDemo(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<DemoOptions>(config.GetSection(DemoOptions.SectionName));
        services.AddScoped<DemoService>();
        services.AddHostedService<DemoResetWorker>();
        return services;
    }

    // Creates the showcase account before the background job starts, so the first run fetches the demo tickers.
    public static async Task PrepareDemoAsync(this WebApplication app)
    {
        using IServiceScope scope = app.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<DemoService>().EnsureShowcaseAsync();
    }
}
