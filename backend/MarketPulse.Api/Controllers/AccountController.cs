using System.Security.Claims;
using MarketPulse.Api.Data;
using MarketPulse.Api.Demo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MarketPulse.Api.Controllers;

// Register and login come from the built-in Identity endpoints under /api/auth.
// These two fill the gaps the React app needs.
[ApiController]
[Route("api/account")]
public class AccountController(SignInManager<AppUser> signInManager) : ControllerBase
{
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        string? email = User.FindFirstValue(ClaimTypes.Email) ?? User.Identity?.Name;
        return Ok(new { email, isDemo = DemoService.IsDemoEmail(email) });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return NoContent();
    }
}
