// Builds the saved sample data used by the fake market and news sources.
// Run with: node tools/generate-sample-data.mjs
// The numbers are invented. A fixed seed keeps the output the same every run.

import { writeFileSync, mkdirSync } from "node:fs";

const outDir = "backend/MarketPulse.Api/SampleData";
const endDate = new Date(Date.UTC(2026, 11, 4)); // a Friday
const tradingDays = 260;

const tickers = [
  { symbol: "AAPL", name: "Apple", start: 190 },
  { symbol: "MSFT", name: "Microsoft", start: 410 },
  { symbol: "NVDA", name: "Nvidia", start: 120 },
  { symbol: "TSLA", name: "Tesla", start: 240 },
  { symbol: "JPM", name: "JPMorgan Chase", start: 205 },
  { symbol: "AMZN", name: "Amazon", start: 180 },
  { symbol: "GOOGL", name: "Alphabet", start: 165 },
  { symbol: "META", name: "Meta Platforms", start: 500 },
];

const positive = [
  "{name} beats quarterly earnings estimates",
  "{name} raises full-year revenue guidance",
  "Analysts upgrade {name} to buy",
  "{name} announces new share buyback program",
  "{name} shares rise on strong product demand",
  "{name} wins major enterprise contract",
  "{name} reports record quarterly sales",
  "{name} expands into new markets with upbeat outlook",
  "Investors cheer {name} cost-cutting plan",
  "{name} raises dividend for shareholders",
];

const negative = [
  "{name} misses quarterly earnings estimates",
  "{name} cuts full-year revenue guidance",
  "Analysts downgrade {name} to sell",
  "{name} faces new regulatory investigation",
  "{name} shares fall after weak sales report",
  "{name} recalls products over safety concerns",
  "{name} loses key executive amid restructuring",
  "{name} hit by lawsuit over business practices",
  "Supply chain problems weigh on {name}",
  "{name} warns of slowing customer demand",
];

const neutral = [
  "{name} to hold annual shareholder meeting",
  "{name} schedules earnings call for next month",
  "{name} names new board member",
  "What to watch from {name} this week",
  "{name} files routine quarterly report",
  "{name} hosts developer conference",
  "{name} updates its corporate website",
  "{name} shares trade flat in quiet session",
];

const sources = ["Sample Wire", "Demo Markets Daily", "Example Finance News"];

// Small seeded random generator (mulberry32) so the data is repeatable.
let seed = 42;
function random() {
  seed |= 0;
  seed = (seed + 0x6d2b79f5) | 0;
  let t = Math.imul(seed ^ (seed >>> 15), 1 | seed);
  t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
  return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
}

function pick(list) {
  return list[Math.floor(random() * list.length)];
}

function noise() {
  // Roughly normal noise from the sum of a few uniform numbers.
  return random() + random() + random() - 1.5;
}

function buildTradingDates() {
  const dates = [];
  const day = new Date(endDate);
  while (dates.length < tradingDays) {
    const weekday = day.getUTCDay();
    if (weekday !== 0 && weekday !== 6) dates.unshift(new Date(day));
    day.setUTCDate(day.getUTCDate() - 1);
  }
  return dates;
}

const dates = buildTradingDates();
const prices = {};
const news = [];

for (const ticker of tickers) {
  let close = ticker.start;
  let yesterdayMood = 0;
  prices[ticker.symbol] = [];

  for (const date of dates) {
    // Mood decides the tone of the day's news: mostly quiet, sometimes good or bad.
    const roll = random();
    const mood = roll < 0.18 ? 1 : roll < 0.32 ? -1 : 0;
    const bigEvent = mood !== 0 && random() < 0.12;

    // Price reacts a little to today's news and a little to yesterday's.
    let dailyReturn = 0.0004 + noise() * 0.012 + mood * 0.004 + yesterdayMood * 0.003;
    if (bigEvent) dailyReturn += mood * (0.035 + random() * 0.02);
    close = Math.max(5, close * (1 + dailyReturn));

    prices[ticker.symbol].push({
      date: date.toISOString().slice(0, 10),
      close: Math.round(close * 100) / 100,
    });

    const templates = mood === 1 ? positive : mood === -1 ? negative : neutral;
    const count = bigEvent ? 5 + Math.floor(random() * 3) : Math.floor(random() * 3);
    for (let i = 0; i < count; i++) {
      // Mix in an occasional neutral headline so busy days are not all one tone.
      const list = random() < 0.25 ? neutral : templates;
      const hour = 8 + Math.floor(random() * 12);
      const minute = Math.floor(random() * 60);
      const published = new Date(date);
      published.setUTCHours(hour, minute);
      const id = `${ticker.symbol}-${date.toISOString().slice(0, 10)}-${i}`;
      news.push({
        ticker: ticker.symbol,
        headline: pick(list).replace("{name}", ticker.name),
        source: pick(sources),
        url: `https://example.com/news/${id.toLowerCase()}`,
        publishedAt: published.toISOString(),
      });
    }

    yesterdayMood = mood;
  }
}

mkdirSync(outDir, { recursive: true });
writeFileSync(
  `${outDir}/tickers.json`,
  JSON.stringify(tickers.map((t) => ({ symbol: t.symbol, name: t.name })), null, 2)
);
writeFileSync(`${outDir}/prices.json`, JSON.stringify(prices));
writeFileSync(`${outDir}/news.json`, JSON.stringify(news));
console.log(`Wrote ${tickers.length} tickers, ${dates.length} days, ${news.length} headlines to ${outDir}`);
