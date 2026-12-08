// Small formatting helpers shared by the components.

// Scores between these values count as neutral (grey).
export const NEUTRAL_BAND = 0.15

export type Tone = 'positive' | 'neutral' | 'negative'

export function toneOf(score: number | null | undefined): Tone {
  if (score == null || Math.abs(score) < NEUTRAL_BAND) return 'neutral'
  return score > 0 ? 'positive' : 'negative'
}

export function formatScore(score: number | null | undefined): string {
  if (score == null) return 'n/a'
  const fixed = score.toFixed(2)
  return score > 0 ? `+${fixed}` : fixed
}

export function formatPrice(value: number | null | undefined): string {
  if (value == null) return 'n/a'
  return value.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
}

export function formatPercent(value: number | null | undefined): string {
  if (value == null) return 'n/a'
  return `${value > 0 ? '+' : ''}${value.toFixed(2)}%`
}

// "2026-12-04" to "Dec 4, 2026". Parsed as UTC so the day never shifts with the time zone.
export function formatDate(isoDate: string): string {
  return new Date(`${isoDate.slice(0, 10)}T00:00:00Z`).toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    year: 'numeric',
    timeZone: 'UTC',
  })
}

export function formatShortDate(isoDate: string): string {
  return new Date(`${isoDate}T00:00:00Z`).toLocaleDateString('en-US', {
    month: 'short',
    day: 'numeric',
    timeZone: 'UTC',
  })
}

export function timeAgo(isoUtc: string | null | undefined, now: Date = new Date()): string {
  if (!isoUtc) return 'never'
  // The API sends UTC times without a "Z", so add it before parsing.
  const then = new Date(isoUtc.endsWith('Z') ? isoUtc : `${isoUtc}Z`)
  const minutes = Math.round((now.getTime() - then.getTime()) / 60000)
  if (minutes < 1) return 'just now'
  if (minutes < 60) return `${minutes} min ago`
  const hours = Math.round(minutes / 60)
  if (hours < 24) return `${hours} h ago`
  return `${Math.round(hours / 24)} d ago`
}
