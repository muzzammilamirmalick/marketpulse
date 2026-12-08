using MarketPulse.Api.Alerts;
using MarketPulse.Api.Signals;

namespace MarketPulse.Api.Jobs;

public static class JobSetup
{
    public static IServiceCollection AddBackgroundJobs(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<AlertOptions>(config.GetSection(AlertOptions.SectionName));
        services.AddSingleton<IAlertEmailSender, SmtpAlertEmailSender>();
        services.AddScoped<AlertService>();
        services.AddScoped<SignalService>();

        services.AddSingleton<RefreshQueue>();
        services.AddScoped<MarketRefreshService>();
        services.AddScoped<TickerPipeline>();
        services.AddHostedService<MarketDataWorker>();
        return services;
    }
}
