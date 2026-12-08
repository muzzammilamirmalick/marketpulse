using System.Security.Claims;
using MarketPulse.Api.Controllers;
using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Sources;
using MarketPulse.Tests.Helpers;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace MarketPulse.Tests.Controllers;

public class WatchlistControllerTests
{
    private readonly AppDbContext _db = TestDb.Create();
    private readonly Mock<IMarketDataSource> _market = new();

    private WatchlistController CreateController(string userId = "user-1")
    {
        _market.Setup(m => m.FindTickerAsync("AAPL", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TickerInfo("AAPL", "Apple"));

        var controller = new WatchlistController(_db, _market.Object, new RefreshQueue(), new FixedClock(new DateTime(2026, 12, 8)));
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "test");
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) },
        };
        return controller;
    }

    private static int? StatusOf(IActionResult result) => (result as ObjectResult)?.StatusCode;

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("WAYTOOLONGSYMBOL")]
    [InlineData("DROP TABLE")]
    public async Task Add_InvalidFormat_Returns400WithoutCallingProvider(string symbol)
    {
        var result = await CreateController().Add(new AddTickerRequest(symbol), default);

        Assert.Equal(400, StatusOf(result));
        _market.Verify(m => m.FindTickerAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Add_UnknownTicker_Returns404()
    {
        var result = await CreateController().Add(new AddTickerRequest("ZZZZ"), default);

        Assert.Equal(404, StatusOf(result));
        Assert.Empty(_db.WatchlistItems);
    }

    [Fact]
    public async Task Add_ValidTicker_SavesItForThisUserOnly()
    {
        var result = await CreateController().Add(new AddTickerRequest(" aapl "), default);

        Assert.IsType<CreatedResult>(result);
        WatchlistItem item = Assert.Single(_db.WatchlistItems);
        Assert.Equal(("user-1", "AAPL"), (item.UserId, item.Symbol));
        Assert.Equal("Apple", _db.Stocks.Single().Name);

        var otherUsersList = await CreateController("user-2").Get(default);
        Assert.Empty(otherUsersList);
    }

    [Fact]
    public async Task Add_SameTickerTwice_Returns409()
    {
        await CreateController().Add(new AddTickerRequest("AAPL"), default);
        var result = await CreateController().Add(new AddTickerRequest("AAPL"), default);

        Assert.Equal(409, StatusOf(result));
    }

    [Fact]
    public async Task Remove_DeletesOnlyFromThisUsersList()
    {
        _db.WatchlistItems.AddRange(
            new WatchlistItem { UserId = "user-1", Symbol = "AAPL" },
            new WatchlistItem { UserId = "user-2", Symbol = "AAPL" });
        _db.SaveChanges();

        var result = await CreateController().Remove("aapl", default);

        Assert.IsType<NoContentResult>(result);
        Assert.Equal("user-2", _db.WatchlistItems.Single().UserId);
    }
}
