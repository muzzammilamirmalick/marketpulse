using System.Globalization;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace MarketPulse.Api.Scoring;

// Asks Claude for a short plain-English summary of one day's scored headlines.
public class ClaudeSummaryWriter(IAnthropicClient client, IOptions<ScoringOptions> options) : ISummaryWriter
{
    private const string Instructions =
        "You write a two-sentence summary of one day's news about a stock for a dashboard. " +
        "Use plain English, mention the main themes, and say whether the overall tone was positive, negative or mixed. " +
        "Do not give investment advice or predict the price.";

    public async Task<string> WriteAsync(string symbol, IReadOnlyList<ScoredHeadline> headlines, CancellationToken cancellationToken = default)
    {
        if (headlines.Count == 0)
        {
            return $"No news for {symbol} today.";
        }

        string list = string.Join("\n", headlines.Select(h =>
            $"- ({h.Score.ToString("+0.00;-0.00;0.00", CultureInfo.InvariantCulture)}) {h.Headline}"));

        Message response = await client.Messages.Create(new MessageCreateParams
        {
            Model = options.Value.Model,
            MaxTokens = 2000,
            System = Instructions,
            OutputConfig = new OutputConfig { Effort = Effort.Low },
            Messages = [new UserMessageParam { Content = $"Ticker: {symbol}\nScored headlines:\n{list}" }],
        }, cancellationToken);

        if (response.StopReason == StopReason.Refusal)
        {
            throw new ScoringFailedException("Claude declined to write this summary.");
        }

        return string.Concat(response.Content.Select(b => b.Value).OfType<TextBlock>().Select(t => t.Text)).Trim();
    }
}
