using MarketPulse.Api.Data;
using MarketPulse.Api.Demo;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Security;
using MarketPulse.Api.Sources;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddDataSources(builder.Configuration);
builder.Services.AddScoring(builder.Configuration);
builder.Services.AddBackgroundJobs(builder.Configuration);
builder.Services.AddDemo(builder.Configuration);
builder.Services.AddAppIdentity();
builder.Services.AddApiRateLimits();

var app = builder.Build();

app.ApplyMigrations();
await app.PrepareDemoAsync();

// Returns a plain error to the client and logs the details on the server.
app.UseExceptionHandler();

// Serves the built React app from wwwroot in production.
app.UseDefaultFiles();
app.UseStaticFiles();

app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

app.MapGroup("/api/auth")
    .MapIdentityApi<AppUser>()
    .AddEndpointFilter(DemoGuard.BlockDemoAccountChanges)
    .RequireRateLimiting(RateLimitSetup.AuthPolicy);
app.MapControllers();
app.MapFallbackToFile("index.html");

app.Run();
