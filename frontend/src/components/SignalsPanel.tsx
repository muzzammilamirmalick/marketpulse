import type { SignalEntry } from '../api/types'
import { formatDate, formatScore } from '../lib/format'

const LABELS: Record<SignalEntry['type'], string> = {
  SentimentDrop: 'Sentiment drop',
  PriceMove: 'Big price move',
  NewsSpike: 'News spike',
}

// The three numbers behind each signal, labelled for its type.
export function signalNumbers(signal: SignalEntry): { label: string; value: string }[] {
  switch (signal.type) {
    case 'SentimentDrop':
      return [
        { label: 'Today', value: formatScore(signal.value) },
        { label: '7-day average', value: formatScore(signal.baseline) },
        { label: 'Alert at a drop of', value: signal.threshold.toFixed(2) },
      ]
    case 'PriceMove':
      return [
        { label: 'Move', value: `${signal.value > 0 ? '+' : ''}${signal.value.toFixed(1)}%` },
        { label: 'Previous close', value: signal.baseline.toFixed(2) },
        { label: 'Alert above', value: `${signal.threshold}%` },
      ]
    case 'NewsSpike':
      return [
        { label: 'Headlines', value: String(signal.value) },
        { label: 'Normal per day', value: signal.baseline.toFixed(1) },
        { label: 'Alert at', value: signal.threshold.toFixed(1) },
      ]
  }
}

interface Props {
  signals: SignalEntry[] | undefined
  onSelectDate: (date: string) => void
}

export function SignalsPanel({ signals, onSelectDate }: Props) {
  return (
    <section className="card">
      <h2>Signals (last 30 days)</h2>
      <p className="muted small">Simple rules: sentiment drop vs the 7-day average, price move over 3%, and unusual news volume.</p>

      {signals === undefined && <p className="muted">Loading</p>}
      {signals?.length === 0 && <p className="muted">No signals in the last 30 days.</p>}

      <ul className="signal-list">
        {signals?.map((signal) => (
          <li key={signal.id}>
            <div className="signal-top">
              <span className={`chip ${signal.type}`}>{LABELS[signal.type]}</span>
              <button className="link small" onClick={() => onSelectDate(signal.date)}>
                {formatDate(signal.date)}
              </button>
            </div>
            <p className="small">{signal.message}</p>
            <dl className="signal-numbers">
              {signalNumbers(signal).map((n) => (
                <div key={n.label}>
                  <dt>{n.label}</dt>
                  <dd className="num">{n.value}</dd>
                </div>
              ))}
            </dl>
          </li>
        ))}
      </ul>
    </section>
  )
}
