import { useEffect, useState } from 'react'
import { getChart, getCorrelation, getNews, getSignals, getSummary } from '../api/endpoints'
import type { ChartRange, WatchlistEntry } from '../api/types'
import { CorrelationCard } from '../components/CorrelationCard'
import { NewsFeed } from '../components/NewsFeed'
import { PriceChart } from '../components/PriceChart'
import { SignalsPanel } from '../components/SignalsPanel'
import { SummaryCard } from '../components/SummaryCard'
import { formatPercent, formatPrice, timeAgo, toneOf } from '../lib/format'
import { useLoad } from '../lib/useLoad'

interface Props {
  entry: WatchlistEntry
  focusDate: string | null
}

export function TickerDetail({ entry, focusDate }: Props) {
  const symbol = entry.symbol
  const [range, setRange] = useState<ChartRange>('3M')
  const [selectedDate, setSelectedDate] = useState<string | null>(focusDate)

  // An alert can point at a day, so follow it when it changes.
  useEffect(() => setSelectedDate(focusDate), [focusDate])

  // When the background job saves new data, these times change and everything below reloads.
  const updated = `${entry.pricesUpdatedAtUtc}|${entry.newsUpdatedAtUtc}`
  const day = selectedDate ?? undefined

  const chart = useLoad(() => getChart(symbol, range), [symbol, range, updated])
  const news = useLoad(() => getNews(symbol, day), [symbol, day, updated])
  const summary = useLoad(() => getSummary(symbol, day), [symbol, day, updated])
  const signals = useLoad(() => getSignals(symbol), [symbol, updated])
  const correlation = useLoad(() => getCorrelation(symbol), [symbol, updated])

  return (
    <div className="detail">
      <header className="ticker-header">
        <div>
          <h1>
            {symbol} <span className="muted name">{entry.name}</span>
          </h1>
          <div className="price-line">
            <span className="big-price num">{formatPrice(entry.lastClose)}</span>
            <span className={`num ${toneOf(entry.changePercent)}-text`}>{formatPercent(entry.changePercent)}</span>
            <span className="muted small">last close</span>
          </div>
        </div>
        <div className="updated muted small">
          <span>Prices updated {timeAgo(entry.pricesUpdatedAtUtc)}</span>
          <span>News updated {timeAgo(entry.newsUpdatedAtUtc)}</span>
        </div>
      </header>

      {entry.lastError && <div className="notice">{entry.lastError}</div>}
      {chart.error && <div className="notice">{chart.error}</div>}

      <PriceChart
        points={chart.data ?? []}
        range={range}
        selectedDate={selectedDate}
        onRangeChange={setRange}
        onSelectDate={setSelectedDate}
      />

      <div className="two-col">
        <SummaryCard summary={summary.data} error={summary.error} />
        <CorrelationCard result={correlation.data} />
      </div>

      <div className="two-col wide-left">
        <NewsFeed news={news.data} selectedDate={selectedDate} onClearDate={() => setSelectedDate(null)} />
        <SignalsPanel signals={signals.data} onSelectDate={setSelectedDate} />
      </div>
    </div>
  )
}
