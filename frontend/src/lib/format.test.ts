import { describe, expect, it } from 'vitest'
import { formatPercent, formatScore, timeAgo, toneOf } from './format'

describe('format helpers', () => {
  it('picks green, grey or red for a score', () => {
    expect(toneOf(0.4)).toBe('positive')
    expect(toneOf(0.1)).toBe('neutral')
    expect(toneOf(-0.3)).toBe('negative')
    expect(toneOf(null)).toBe('neutral')
  })

  it('formats scores and percents with a sign', () => {
    expect(formatScore(0.5)).toBe('+0.50')
    expect(formatScore(-0.25)).toBe('-0.25')
    expect(formatPercent(-3.456)).toBe('-3.46%')
  })

  it('describes how long ago something was updated', () => {
    const now = new Date('2026-12-08T12:00:00Z')
    expect(timeAgo('2026-12-08T11:55:00', now)).toBe('5 min ago')
    expect(timeAgo('2026-12-08T09:00:00Z', now)).toBe('3 h ago')
    expect(timeAgo(null, now)).toBe('never')
  })
})
