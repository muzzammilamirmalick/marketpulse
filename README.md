# MarketPulse

MarketPulse tracks stocks, reads the news about them, scores each headline from -1 to +1 with Claude, and draws that score next to the price so you can see whether the news moved the stock.

> **For learning and demo use. Not financial advice.**

![Dashboard](docs/screenshots/dashboard.png)

## Features

- **Watchlist.** Each user has their own list. Tickers are checked against the data provider before they are added.
- **Price and sentiment chart.** Daily close for 1 month, 3 months or 1 year, with the daily average headline score as bars on a second axis. Click a day to see its headlines.
- **News feed.** Headlines with source, time, a green, grey or red score badge, and a one-sentence reason for the score.
- **Daily summary.** A short plain-English summary of each day's news, built from the scored headlines.
- **Signals.** Three plain rules, each shown with the numbers behind it:
  - sentiment dropped sharply compared to the 7-day average
  - the price moved more than 3% in a day
  - far more news than normal for that ticker
- **Correlation view.** How often a positive news day was followed by a price rise the next day, how many days that is based on, and how often the price rose on any day for comparison. It says plainly when there is not enough data.
- **Alerts.** In-app alerts when a signal fires for a ticker on your watchlist, plus email when SMTP is set up.
- **Runs with no keys.** A fake data source with saved sample data and a free keyword scorer let the whole app run without any API keys.

## Architecture

```mermaid
flowchart LR
    subgraph Browser
        UI[React + Vite + Recharts]
    end

    subgraph API[ASP.NET Core Web API]
        C[Controllers<br/>Identity login<br/>rate limits]
        W[MarketDataWorker<br/>BackgroundService]
        P[TickerPipeline]
        S[Scoring + cache]
        G[Signals + alerts]
    end

    subgraph Providers
        MD[IMarketDataSource<br/>Alpha Vantage or sample data]
        NS[INewsSource<br/>Alpha Vantage or sample data]
        AI[Claude<br/>or keyword scorer]
    end

    DB[(PostgreSQL)]

    UI -- "/api, login cookie" --> C
    C --> DB
    C -- "new ticker" --> W
    W -- "every hour" --> P
    P --> MD
    P --> NS
    P --> S
    S --> AI
    P --> G
    P --> DB
```

Every hour, and right after a user adds a ticker, the background job runs the pipeline for each watched ticker:

1. **Refresh:** fetch daily closes and news, save only what is new.
2. **Score:** score unscored headlines, using the cache first.
3. **Summarise:** rewrite a day's summary only if that day has new headlines.
4. **Signals:** run the three rules over the last 30 days and save new signals.
5. **Alerts:** create an alert for every user watching that ticker, and send email if it is set up.

Calls to the market data provider go through `ProviderThrottle`, which sends them one at a time with a gap between calls and retries with a growing wait (2s, 4s, 8s) when a call fails or the provider says the quota is used up. Each ticker stores when its prices and news were last updated, and the UI shows those times.

## How scoring works

Each headline goes to Claude (`claude-opus-5-5` by default, at low effort since the task is small) with a short instruction to rate how positive or negative it is for the company's stock. Structured output forces the reply into this shape:

```json
{ "score": 0.6, "reason": "Beating earnings estimates usually lifts the stock." }
```

The score is clamped to the range -1 to +1 and rounded to two decimals.

**Cache.** Before scoring, the headline is lower-cased, its spaces are collapsed, and it is hashed with SHA-256. If that hash is already in the `HeadlineScores` table, the saved score is reused. The same headline is never sent to Claude twice, even when it appears for several tickers or on several days. Each refresh is also capped at 40 new Claude calls per ticker (`Scoring:MaxNewHeadlinesPerRun`), so a busy news day cannot run up a big bill. Cached headlines do not count toward the cap.

**Without a key.** `KeywordHeadlineScorer` counts positive words (beats, raises, upgrade) and negative words (misses, cuts, lawsuit) and scores the difference. It is crude but free, and the rest of the app works the same.

**Daily sentiment** is the average score of a day's headlines. A day counts as positive in the correlation view when that average is above +0.1.

## Run it locally with the sample data

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), [Node.js 20 or newer](https://nodejs.org) and PostgreSQL.

**1. Start PostgreSQL.** With Docker:

```bash
echo POSTGRES_PASSWORD=pick-a-local-password > .env
docker compose up -d
```

Or use a PostgreSQL you already have installed.

**2. Give the API the database password** using user-secrets, which are stored outside the repo:

```bash
dotnet user-secrets set "ConnectionStrings:Default" \
  "Host=localhost;Port=5432;Database=marketpulse;Username=postgres;Password=pick-a-local-password" \
  --project backend/MarketPulse.Api
```

**3. Run the API.** It creates the tables on first start.

```bash
dotnet run --project backend/MarketPulse.Api
```

**4. Run the frontend** in a second terminal:

```bash
cd frontend
npm install
npm run dev
```

Open http://localhost:5173, create an account, and add `ZPHR`. The sample data covers eight made-up companies (ZPHR, QWNT, BLTX, VXLA, MRWD, FJRD, KRVO and HYVN), with about a year of invented prices and headlines. Dates are moved forward so the newest day is always recent. The header shows "Sample data" so nobody mistakes it for real prices.

## Add real keys

All keys go in user-secrets locally and in App Service settings in Azure. None of them belong in `appsettings.json`.

**Real market data and news** (free key from [Alpha Vantage](https://www.alphavantage.co/support/#api-key)):

```bash
dotnet user-secrets set "MarketData:Provider" "AlphaVantage" --project backend/MarketPulse.Api
dotnet user-secrets set "MarketData:AlphaVantageApiKey" "<your key>" --project backend/MarketPulse.Api
dotnet user-secrets set "MarketData:RefreshMinutes" "360" --project backend/MarketPulse.Api
```

The free tier allows 25 calls a day and 5 a minute. Each refresh uses 2 calls per ticker, so refreshing every 6 hours keeps about 3 tickers inside the daily limit. The free daily price series covers about 100 trading days, and the database keeps older days, so the 1 year view fills in over time.

**Claude scoring** (key from the [Anthropic Console](https://console.anthropic.com)):

```bash
dotnet user-secrets set "Anthropic:ApiKey" "<your key>" --project backend/MarketPulse.Api
```

Restart the API after changing secrets. The header shows which data source and scorer are active.

**Email alerts** (any SMTP server, for example SendGrid):

```bash
dotnet user-secrets set "Alerts:SmtpHost" "smtp.sendgrid.net" --project backend/MarketPulse.Api
dotnet user-secrets set "Alerts:SmtpUser" "apikey" --project backend/MarketPulse.Api
dotnet user-secrets set "Alerts:SmtpPassword" "<key>" --project backend/MarketPulse.Api
dotnet user-secrets set "Alerts:FromAddress" "alerts@yourdomain.com" --project backend/MarketPulse.Api
```

## Tests

```bash
dotnet test                 # 65 API tests (xUnit, Moq, EF Core in-memory)
cd frontend && npm test     # 18 frontend tests (Vitest, Testing Library)
```

The API tests mock the data sources and the scorer, so no keys or database are needed. They cover the signal rules, the correlation math, the score cache, the background job, the request throttle and the watchlist rules. GitHub Actions runs both suites on every push.

## Security

- Login with ASP.NET Core Identity and an HTTP-only cookie. Every watchlist and alert query is filtered by the signed-in user.
- Accounts lock for a few minutes after 5 wrong passwords.
- Rate limits: 120 requests a minute per user, 10 ticker adds a minute, 10 login or register attempts a minute per IP address.
- Keys are only read from configuration. Error logs record the message, never the request URL that carries the Alpha Vantage key.

## Project layout

```
backend/MarketPulse.Api
  Sources/      IMarketDataSource, INewsSource, Alpha Vantage and fake versions, ProviderThrottle
  Data/         Entities, DbContext, migrations
  Jobs/         MarketDataWorker (BackgroundService), TickerPipeline, MarketRefreshService
  Scoring/      Claude and keyword scorers, score cache, daily summaries
  Signals/      SignalRules (plain C# rules), SignalService
  Analysis/     CorrelationCalculator, shared queries
  Alerts/       In-app alerts and SMTP email
  Controllers/  The JSON API used by the React app
  Security/     Identity and rate limit setup
backend/MarketPulse.Tests   xUnit tests
frontend/                   React + Vite + TypeScript app
tools/                      Script that generated the sample data
docs/                       Azure deploy plan and screenshots
```

## Deploying

See [docs/deploy-azure.md](docs/deploy-azure.md) for the Azure App Service and Azure Database for PostgreSQL plan.

## Limits worth knowing

- Correlation is not causation. The correlation view shows a past pattern, not a prediction, and the UI says so.
- Alpha Vantage news times are in US Eastern time and are treated as UTC, so a headline late in the evening can land on the next day.
- The keyword scorer is only a stand-in. Use Claude for scores worth looking at.
- The background job runs inside the web app, so run one instance only.
