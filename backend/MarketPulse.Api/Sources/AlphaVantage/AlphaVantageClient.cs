using System.Text.Json;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Sources.AlphaVantage;

// One small HTTP helper shared by the market and news sources.
// Every call goes through the throttle so we stay inside the free tier limits.
public class AlphaVantageClient(HttpClient http, ProviderThrottle throttle, IOptions<MarketDataOptions> options)
{
    public const string BaseUrl = "https://www.alphavantage.co/query";

    public Task<JsonDocument> GetAsync(string query, CancellationToken cancellationToken)
    {
        return throttle.RunAsync(async () =>
        {
            // The key is added here and never logged.
            string url = $"{BaseUrl}?{query}&apikey={Uri.EscapeDataString(options.Value.AlphaVantageApiKey ?? "")}";
            using HttpResponseMessage response = await http.GetAsync(url, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using Stream body = await response.Content.ReadAsStreamAsync(cancellationToken);
            JsonDocument doc = await JsonDocument.ParseAsync(body, cancellationToken: cancellationToken);

            // Alpha Vantage returns 200 with a "Note" or "Information" message when you hit the limit.
            if (doc.RootElement.TryGetProperty("Note", out _) || doc.RootElement.TryGetProperty("Information", out _))
            {
                doc.Dispose();
                throw new ProviderLimitException("Alpha Vantage rate limit reached");
            }

            return doc;
        }, cancellationToken);
    }
}
