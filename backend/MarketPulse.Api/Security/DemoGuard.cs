using MarketPulse.Api.Demo;
using Microsoft.AspNetCore.Identity.Data;

namespace MarketPulse.Api.Security;

// Runs before the built-in Identity endpoints under /api/auth.
public static class DemoGuard
{
    public static async ValueTask<object?> BlockDemoAccountChanges(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        HttpContext http = context.HttpContext;

        // Demo accounts are shared by strangers, so nobody may change their email or password.
        if (http.Request.Path.StartsWithSegments("/api/auth/manage") && DemoService.IsDemoEmail(http.User.Identity?.Name))
        {
            return Results.Problem("Demo accounts cannot be changed. Create your own account to do that.", statusCode: 403);
        }

        // The demo email domain is reserved, because those accounts are deleted every night.
        RegisterRequest? register = context.Arguments.OfType<RegisterRequest>().FirstOrDefault();
        if (register is not null && DemoService.IsDemoEmail(register.Email))
        {
            return Results.Problem("That email address is reserved for the demo.", statusCode: 400);
        }

        return await next(context);
    }
}
