using MarketPulse.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace MarketPulse.Tests.Helpers;

public static class TestDb
{
    // Each call gets its own empty in-memory database.
    public static AppDbContext Create(string? name = null)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }
}
