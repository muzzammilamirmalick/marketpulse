using MarketPulse.Api.Data;
using MarketPulse.Api.Demo;
using MarketPulse.Api.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace MarketPulse.Api.Controllers;

[ApiController]
[Route("api/demo")]
public class DemoController(DemoService demo, SignInManager<AppUser> signInManager) : ControllerBase
{
    // "Try the demo": makes a fresh demo account and signs the visitor in. No sign-up needed.
    [HttpPost("login")]
    [EnableRateLimiting(RateLimitSetup.DemoLoginPolicy)]
    public async Task<IActionResult> Login(CancellationToken cancellationToken)
    {
        if (!demo.IsAvailable)
        {
            return Problem("The demo is not available on this server.", statusCode: 503);
        }

        AppUser visitor = await demo.CreateVisitorAsync(cancellationToken);
        await signInManager.SignInAsync(visitor, isPersistent: false);
        return NoContent();
    }
}
