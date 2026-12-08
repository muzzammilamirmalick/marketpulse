// Builds the saved sample data used by the fake market and news sources.
// Run with: node tools/generate-sample-data.mjs
// Every company, price and headline here is made up. A fixed seed keeps the output the same every run.

import { writeFileSync, mkdirSync } from "node:fs";

const outDir = "backend/MarketPulse.Api/SampleData";
const endDate = new Date(Date.UTC(2026, 11, 4)); // a Friday
const tradingDays = 260;

const tickers = [
  { symbol: "ZPHR", name: "Zephyrline Aerospace", short: "Zephyrline", start: 190 },
  { symbol: "QWNT", name: "Quillwind Software", short: "Quillwind", start: 410 },
  { symbol: "BLTX", name: "Boltrix Semiconductors", short: "Boltrix", start: 120 },
  { symbol: "VXLA", name: "Vexla Motors", short: "Vexla", start: 240 },
  { symbol: "MRWD", name: "Marrowood Bank", short: "Marrowood", start: 205 },
  { symbol: "FJRD", name: "Fjordline Logistics", short: "Fjordline", start: 180 },
  { symbol: "KRVO", name: "Kerova Therapeutics", short: "Kerova", start: 165 },
  { symbol: "HYVN", name: "Hyvana Foods", short: "Hyvana", start: 95 },
];

// Each template has a saved score and reason. The app uses these when no
// Anthropic key is set, or when the hourly AI budget has been used up.
const positive = [
  ["{name} beats quarterly earnings estimates", 0.7, "Beating earnings estimates usually lifts the stock."],
  ["{name} raises full-year revenue guidance", 0.75, "Higher guidance signals management expects stronger sales."],
  ["Analysts upgrade {name} to buy", 0.6, "An analyst upgrade often draws new buyers."],
  ["{name} announces new share buyback program", 0.5, "Buybacks return cash to shareholders and support the price."],
  ["{name} shares rise on strong product demand", 0.55, "Strong demand points to healthy future sales."],
  ["{name} wins major enterprise contract", 0.6, "A large contract adds reliable revenue."],
  ["{name} reports record quarterly sales", 0.7, "Record sales show the business is growing."],
  ["{name} expands into new markets with upbeat outlook", 0.45, "Expansion with a confident outlook suggests growth ahead."],
  ["Investors cheer {name} cost-cutting plan", 0.4, "Lower costs can raise profits, and investors reacted well."],
  ["{name} raises dividend for shareholders", 0.45, "A higher dividend signals confidence in steady cash flow."],
];

const negative = [
  ["{name} misses quarterly earnings estimates", -0.7, "Missing estimates usually pushes the stock down."],
  ["{name} cuts full-year revenue guidance", -0.75, "Lower guidance means management expects weaker sales."],
  ["Analysts downgrade {name} to sell", -0.6, "A downgrade to sell can trigger selling."],
  ["{name} faces new regulatory investigation", -0.55, "An investigation creates legal risk and uncertainty."],
  ["{name} shares fall after weak sales report", -0.6, "Weak sales point to slowing business."],
  ["{name} recalls products over safety concerns", -0.65, "Recalls cost money and can hurt the brand."],
  ["{name} loses key executive amid restructuring", -0.45, "Losing a leader during a shake-up adds uncertainty."],
  ["{name} hit by lawsuit over business practices", -0.5, "A lawsuit may lead to fines and bad press."],
  ["Supply chain problems weigh on {name}", -0.45, "Supply problems can delay products and cut sales."],
  ["{name} warns of slowing customer demand", -0.65, "A demand warning suggests lower future revenue."],
];

const neutral = [
  ["{name} to hold annual shareholder meeting", 0, "A routine meeting with no clear effect on the business."],
  ["{name} schedules earnings call for next month", 0, "Announcing a date says nothing about the results."],
  ["{name} names new board member", 0.05, "Board changes rarely move the stock on their own."],
  ["What to watch from {name} this week", 0, "A preview with no new information."],
  ["{name} files routine quarterly report", 0, "A routine filing with no surprise in the headline."],
  ["{name} hosts developer conference", 0.1, "Events can build interest, but the headline has no news."],
  ["{name} updates its corporate website", 0, "A website update has no effect on the business."],
  ["{name} shares trade flat in quiet session", 0, "Flat trading shows no reaction either way."],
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
        headline: pick(list)[0].replace("{name}", ticker.short),
        source: pick(sources),
        url: `https://example.com/news/${id.toLowerCase()}`,
        publishedAt: published.toISOString(),
      });
    }

    yesterdayMood = mood;
  }
}

// One saved score per possible headline, keyed by the exact headline text.
const scores = {};
for (const ticker of tickers) {
  for (const [template, score, reason] of [...positive, ...negative, ...neutral]) {
    scores[template.replace("{name}", ticker.short)] = { score, reason };
  }
}

mkdirSync(outDir, { recursive: true });
writeFileSync(
  `${outDir}/tickers.json`,
  JSON.stringify(tickers.map((t) => ({ symbol: t.symbol, name: t.name })), null, 2)
);
writeFileSync(`${outDir}/prices.json`, JSON.stringify(prices));
writeFileSync(`${outDir}/news.json`, JSON.stringify(news));
writeFileSync(`${outDir}/scores.json`, JSON.stringify(scores, null, 2));
console.log(`Wrote ${tickers.length} tickers, ${dates.length} days, ${news.length} headlines, ${Object.keys(scores).length} saved scores to ${outDir}`);
