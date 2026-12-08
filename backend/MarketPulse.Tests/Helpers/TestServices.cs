using MarketPulse.Api.Jobs;
using Microsoft.Extensions.DependencyInjection;

namespace MarketPulse.Tests.Helpers;

public static class TestServices
{
    // Registers the same pipeline classes the real app uses.
    public static void AddPipeline(IServiceCollection services)
    {
        services.AddScoped<MarketRefreshService>();
        services.AddScoped<TickerPipeline>();
    }
}
