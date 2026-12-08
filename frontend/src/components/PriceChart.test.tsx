import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { ChartPoint } from '../api/types'
import { buildChartRows, daysWithNews, priceDomain } from './chartData'
import { ChartTooltip, PriceChart } from './PriceChart'

const points: ChartPoint[] = [
  { date: '2026-12-01', close: 100, sentiment: 0.5, headlineCount: 2 },
  { date: '2026-12-02', close: 104, sentiment: null, headlineCount: 0 },
  { date: '2026-12-03', close: 98, sentiment: -0.6, headlineCount: 5 },
  { date: '2026-12-04', close: 99, sentiment: 0.05, headlineCount: 1 },
]

describe('PriceChart', () => {
  it('shows an empty state when there is no price data', () => {
    render(<PriceChart points={[]} range="3M" selectedDate={null} onRangeChange={vi.fn()} onSelectDate={vi.fn()} />)
    expect(screen.getByText(/No price data yet/)).toBeInTheDocument()
  })

  it('marks the current range and reports range changes', async () => {
    const onRangeChange = vi.fn()
    render(<PriceChart points={points} range="3M" selectedDate={null} onRangeChange={onRangeChange} onSelectDate={vi.fn()} />)

    expect(screen.getByRole('button', { name: '3M' })).toHaveAttribute('aria-pressed', 'true')
    await userEvent.click(screen.getByRole('button', { name: '1Y' }))
    expect(onRangeChange).toHaveBeenCalledWith('1Y')
  })

  it('says how many days in the range have news', () => {
    render(<PriceChart points={points} range="1M" selectedDate={null} onRangeChange={vi.fn()} onSelectDate={vi.fn()} />)
    expect(screen.getByText('3 of 4 trading days in this range have scored news.')).toBeInTheDocument()
  })
})

describe('ChartTooltip', () => {
  it('shows close and sentiment for the hovered day', () => {
    render(<ChartTooltip active payload={[{ payload: buildChartRows(points)[2] }]} />)
    expect(screen.getByText('Dec 3, 2026')).toBeInTheDocument()
    expect(screen.getByText('Close: 98.00')).toBeInTheDocument()
    expect(screen.getByText('Sentiment: -0.60 from 5 headlines')).toBeInTheDocument()
  })

  it('says "no news" on days without headlines', () => {
    render(<ChartTooltip active payload={[{ payload: buildChartRows(points)[1] }]} />)
    expect(screen.getByText('Sentiment: no news')).toBeInTheDocument()
  })
})

describe('chart data helpers', () => {
  it('colours each bar by tone', () => {
    expect(buildChartRows(points).map((r) => r.tone)).toEqual(['positive', 'neutral', 'negative', 'neutral'])
  })

  it('pads the price axis around the lowest and highest close', () => {
    const [low, high] = priceDomain(points)
    expect(low).toBeLessThan(98)
    expect(high).toBeGreaterThan(104)
  })

  it('counts days with news', () => {
    expect(daysWithNews(points)).toBe(3)
  })
})
