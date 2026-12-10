// Takes the three landing page screenshots and records a short GIF of the main flow.
// Needs the API running with the built frontend (it serves both on one port).
//
//   cd tools && npm install
//   node record-demo.mjs http://localhost:5088
//
// Uses the Edge browser already on the machine, so nothing extra is downloaded.

import { mkdirSync, writeFileSync } from "node:fs";
import { chromium } from "playwright-core";
import { PNG } from "pngjs";
import gifenc from "gifenc";

const { GIFEncoder, quantize, applyPalette } = gifenc;

const baseUrl = process.argv[2] ?? "http://localhost:5088";
const shotsDir = "../frontend/public/screenshots";
const gifPath = "../docs/demo.gif";
const width = 1200;
const height = 750;
const frameMs = 250;

// Headless browsers draw no mouse pointer, so add a small dot that follows the mouse.
const cursorScript = `
  window.addEventListener('DOMContentLoaded', () => {
    const dot = document.createElement('div');
    dot.style.cssText = 'position:fixed;z-index:99999;width:14px;height:14px;border-radius:50%;background:rgba(255,255,255,0.85);border:2px solid #4f8cff;pointer-events:none;transform:translate(-50%,-50%);left:-20px;top:-20px';
    document.body.appendChild(dot);
    window.addEventListener('mousemove', (e) => { dot.style.left = e.clientX + 'px'; dot.style.top = e.clientY + 'px'; });
  });
`;

mkdirSync(shotsDir, { recursive: true });
mkdirSync("../docs", { recursive: true });

const browser = await chromium.launch({ channel: "msedge" });
const page = await browser.newPage({ viewport: { width, height } });
await page.addInitScript(cursorScript);

// Collect frames in the background while the steps below run.
const frames = [];
let recording = false;
async function recordLoop() {
  while (recording) {
    const started = Date.now();
    frames.push(await page.screenshot());
    const wait = frameMs - (Date.now() - started);
    if (wait > 0) await page.waitForTimeout(wait);
  }
}

async function glide(x, y) {
  await page.mouse.move(x, y, { steps: 12 });
}

async function glideTo(locator) {
  const box = await locator.boundingBox();
  await glide(box.x + box.width / 2, box.y + box.height / 2);
}

async function pause(ms) {
  await page.waitForTimeout(ms);
}

// 1. Landing page, then one click into the demo.
await page.goto(baseUrl);
await page.getByRole("button", { name: "Try the demo" }).waitFor();
await page.mouse.move(width / 2, height - 80);

recording = true;
const loop = recordLoop();

await pause(2000);
await glideTo(page.getByRole("button", { name: "Try the demo" }));
await pause(300);
await page.getByRole("button", { name: "Try the demo" }).click();

// 2. Dashboard with the chart.
const chart = page.locator(".recharts-wrapper").first();
await chart.waitFor({ timeout: 20000 });
await pause(2500);
await page.screenshot({ path: `${shotsDir}/dashboard.png` });

// 3. Hover across the chart, then click a day to load its headlines.
const box = await chart.boundingBox();
await glide(box.x + box.width * 0.35, box.y + box.height * 0.5);
await glide(box.x + box.width * 0.78, box.y + box.height * 0.5);
await pause(600);
await page.mouse.click(box.x + box.width * 0.78, box.y + box.height * 0.5);
await page.getByRole("heading", { name: /Headlines on/ }).waitFor();
await pause(800);
await page.getByRole("heading", { name: /Headlines on/ }).scrollIntoViewIfNeeded();
await page.mouse.wheel(0, 200);
await pause(2000);
await page.screenshot({ path: `${shotsDir}/headlines.png` });

// 4. A close-up of the signals and "does good news lead to a rise" cards.
// The dashboard fits on one screen, so a plain screenshot here would match the headlines one.
const signalsCard = page.getByRole("heading", { name: /Signals/ }).locator("xpath=ancestor::section[1] | ancestor::div[contains(@class,'card')][1]").first();
const riseCard = page.getByRole("heading", { name: /good news/i }).locator("xpath=ancestor::section[1] | ancestor::div[contains(@class,'card')][1]").first();
const a = await riseCard.boundingBox();
const b = await signalsCard.boundingBox();
const pad = 16;
const left = Math.max(0, Math.min(a.x, b.x) - pad);
const top = Math.max(0, Math.min(a.y, b.y) - pad);
const right = Math.min(width, Math.max(a.x + a.width, b.x + b.width) + pad);
const bottom = Math.min(height, Math.max(a.y + a.height, b.y + b.height) + pad);
await page.mouse.move(5, 5); // Keep the cursor dot out of the close-up.
await pause(1200);
await page.screenshot({ path: `${shotsDir}/signals.png`, clip: { x: left, y: top, width: right - left, height: bottom - top } });

// 5. Back to the top, switch to the 1 year view, then pick another ticker.
await page.evaluate(() => window.scrollTo({ top: 0, behavior: "smooth" }));
await pause(900);
await glideTo(page.getByRole("button", { name: "1Y" }));
await page.getByRole("button", { name: "1Y" }).click();
await pause(2000);
const second = page.locator(".ticker-list li").nth(1);
await glideTo(second);
await second.locator(".ticker-main").click();
await pause(2500);

recording = false;
await loop;
await browser.close();

// Turn the PNG frames into one GIF.
const gif = GIFEncoder();
for (const frame of frames) {
  const { data } = PNG.sync.read(frame);
  const palette = quantize(data, 128);
  gif.writeFrame(applyPalette(data, palette), width, height, { palette, delay: frameMs });
}
gif.finish();
writeFileSync(gifPath, gif.bytes());

const seconds = (frames.length * frameMs) / 1000;
console.log(`Saved 3 screenshots and a ${seconds.toFixed(1)}s GIF with ${frames.length} frames to ${gifPath}`);
