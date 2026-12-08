using MarketPulse.Api.Sources;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddDataSources(builder.Configuration);

var app = builder.Build();

app.MapControllers();

app.Run();
