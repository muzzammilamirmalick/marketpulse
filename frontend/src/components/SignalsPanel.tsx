import type { SignalEntry } from '../api/types'
import { formatDate } from '../lib/format'
import { SIGNAL_LABELS, signalNumbers } from '../lib/signalNumbers'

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
              <span className={`chip ${signal.type}`}>{SIGNAL_LABELS[signal.type]}</span>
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
