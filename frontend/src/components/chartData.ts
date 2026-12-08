import type { ChartPoint } from '../api/types'
import { toneOf, type Tone } from '../lib/format'

export interface ChartRow extends ChartPoint {
  tone: Tone
}

// Adds the colour group for each sentiment bar.
export function buildChartRows(points: ChartPoint[]): ChartRow[] {
  return points.map((p) => ({ ...p, tone: toneOf(p.sentiment) }))
}

// Pads the price axis a little so the line does not touch the top and bottom edges.
export function priceDomain(points: ChartPoint[]): [number, number] {
  if (points.length === 0) return [0, 1]
  const closes = points.map((p) => p.close)
  const low = Math.min(...closes)
  const high = Math.max(...closes)
  const pad = Math.max((high - low) * 0.08, high * 0.01)
  return [Math.floor(low - pad), Math.ceil(high + pad)]
}

export function daysWithNews(points: ChartPoint[]): number {
  return points.filter((p) => p.sentiment !== null).length
}
