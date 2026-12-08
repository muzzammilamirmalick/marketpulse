using MarketPulse.Api.Data;
using MarketPulse.Api.Jobs;
using MarketPulse.Api.Scoring;
using MarketPulse.Api.Sources;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDatabase(builder.Configuration);
builder.Services.AddDataSources(builder.Configuration);
builder.Services.AddScoring(builder.Configuration);
builder.Services.AddBackgroundJobs(builder.Configuration);

builder.Services.AddAuthorization();
builder.Services.AddIdentityApiEndpoints<AppUser>()
    .AddEntityFrameworkStores<AppDbContext>();

var app = builder.Build();

app.ApplyMigrations();

app.UseAuthentication();
app.UseAuthorization();

app.MapGroup("/api/auth").MapIdentityApi<AppUser>();
app.MapControllers();

app.Run();
