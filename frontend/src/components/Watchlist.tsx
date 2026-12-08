import { useState, type FormEvent } from 'react'
import type { WatchlistEntry } from '../api/types'
import { formatPercent, formatPrice, formatScore, toneOf } from '../lib/format'

interface Props {
  entries: WatchlistEntry[]
  selected: string | null
  onSelect: (symbol: string) => void
  onAdd: (symbol: string) => Promise<void>
  onRemove: (symbol: string) => Promise<void>
}

export function Watchlist({ entries, selected, onSelect, onAdd, onRemove }: Props) {
  const [symbol, setSymbol] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const clean = symbol.trim().toUpperCase()
    if (!/^[A-Z][A-Z.-]{0,9}$/.test(clean)) {
      setError('Enter a ticker symbol like ZPHR.')
      return
    }

    setBusy(true)
    setError(null)
    try {
      await onAdd(clean)
      setSymbol('')
    } catch (e) {
      setError(e instanceof Error ? e.message : 'Could not add that ticker.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <section className="card watchlist">
      <h2>Watchlist</h2>
      <form className="add-form" onSubmit={handleSubmit}>
        <input
          aria-label="Ticker symbol"
          placeholder="Add ticker, e.g. BLTX"
          value={symbol}
          onChange={(e) => setSymbol(e.target.value)}
          maxLength={10}
        />
        <button type="submit" className="primary" disabled={busy || symbol.trim() === ''}>
          {busy ? 'Adding' : 'Add'}
        </button>
      </form>
      {error && <p className="form-error" role="alert">{error}</p>}

      {entries.length === 0 ? (
        <p className="muted small">Your watchlist is empty. Add a ticker to start tracking it.</p>
      ) : (
        <ul className="ticker-list">
          {entries.map((entry) => (
            <li key={entry.symbol} className={entry.symbol === selected ? 'selected' : ''}>
              <button className="ticker-main" onClick={() => onSelect(entry.symbol)}>
                <span className="ticker-top">
                  <span className="symbol">{entry.symbol}</span>
                  <span className="num">{formatPrice(entry.lastClose)}</span>
                </span>
                <span className="ticker-bottom">
                  <span className="muted truncate">{entry.name}</span>
                  <span className={`num ${toneOf(entry.changePercent)}-text`}>{formatPercent(entry.changePercent)}</span>
                </span>
                <span className="ticker-bottom">
                  <span className="muted small">Sentiment</span>
                  <span className={`num small ${toneOf(entry.latestSentiment)}-text`}>{formatScore(entry.latestSentiment)}</span>
                </span>
              </button>
              <button className="remove" aria-label={`Remove ${entry.symbol}`} title="Remove" onClick={() => onRemove(entry.symbol)}>
                ×
              </button>
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}
