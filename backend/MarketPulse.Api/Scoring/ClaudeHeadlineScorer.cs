using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Scoring;

// Asks Claude to score one headline and explain the score in one sentence.
public class ClaudeHeadlineScorer(IAnthropicClient client, IOptions<ScoringOptions> options) : IHeadlineScorer
{
    private const string Instructions =
        "You rate financial news headlines for how positive or negative they are for the company's stock. " +
        "Give a score from -1 (very negative) to 1 (very positive), where 0 is neutral. " +
        "Give a one-sentence reason in plain English. Judge only the headline text.";

    // Structured output makes Claude reply with exactly this JSON shape.
    private static readonly Dictionary<string, JsonElement> Schema = new()
    {
        ["type"] = JsonSerializer.SerializeToElement("object"),
        ["properties"] = JsonSerializer.SerializeToElement(new
        {
            score = new { type = "number" },
            reason = new { type = "string" },
        }),
        ["required"] = JsonSerializer.SerializeToElement(new[] { "score", "reason" }),
        ["additionalProperties"] = JsonSerializer.SerializeToElement(false),
    };

    public string Name => options.Value.Model;

    public async Task<ScoreResult> ScoreAsync(string headline, CancellationToken cancellationToken = default)
    {
        Message response = await client.Messages.Create(new MessageCreateParams
        {
            Model = options.Value.Model,
            MaxTokens = 2000,
            System = Instructions,
            // Scoring one headline is a small task, so low effort keeps it fast and cheap.
            OutputConfig = new OutputConfig
            {
                Effort = Effort.Low,
                Format = new JsonOutputFormat { Schema = Schema },
            },
            Messages = [new UserMessageParam { Content = $"Headline: {headline}" }],
        }, cancellationToken);

        if (response.StopReason == StopReason.Refusal)
        {
            throw new ScoringFailedException("Claude declined to score this headline.");
        }

        string json = string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text));
        return Parse(json);
    }

    // Public so tests can check the parsing without calling the API.
    public static ScoreResult Parse(string json)
    {
        try
        {
            using JsonDocument doc = JsonDocument.Parse(json);
            double score = doc.RootElement.GetProperty("score").GetDouble();
            string reason = doc.RootElement.GetProperty("reason").GetString() ?? "";
            return new ScoreResult(Math.Clamp(Math.Round(score, 2), -1, 1), reason.Trim());
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new ScoringFailedException("Claude returned a reply we could not read.");
        }
    }
}
