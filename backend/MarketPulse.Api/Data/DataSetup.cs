using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Api.Data;

public static class DataSetup
{
    public static IServiceCollection AddDatabase(this IServiceCollection services, IConfiguration config)
    {
        // The password is not in appsettings.json. Locally it comes from user-secrets,
        // in Azure it comes from the App Service connection string setting.
        string connectionString = config.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Missing connection string 'Default'.");

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        return services;
    }

    // Applies any new migrations on startup so a fresh database is ready to use.
    public static void ApplyMigrations(this WebApplication app)
    {
        using IServiceScope scope = app.Services.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        if (db.Database.IsRelational())
        {
            db.Database.Migrate();
        }
    }
}
