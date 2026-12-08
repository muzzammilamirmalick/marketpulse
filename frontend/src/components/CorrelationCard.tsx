import type { CorrelationResult } from '../api/types'

function percent(rate: number | null) {
  return rate === null ? 'n/a' : `${Math.round(rate * 100)}%`
}

export function CorrelationCard({ result }: { result: CorrelationResult | undefined }) {
  return (
    <section className="card">
      <h2>Does good news lead to a rise?</h2>
      {!result ? (
        <p className="muted">Loading</p>
      ) : (
        <>
          <div className="stat-row">
            <div className="stat">
              <span className="stat-value">{result.enoughData ? percent(result.riseRate) : 'n/a'}</span>
              <span className="muted small">rose the day after positive news</span>
            </div>
            <div className="stat">
              <span className="stat-value">{percent(result.baselineRiseRate)}</span>
              <span className="muted small">rose on any day</span>
            </div>
            <div className="stat">
              <span className="stat-value">{result.positiveDays}</span>
              <span className="muted small">positive news days used</span>
            </div>
          </div>
          <p className={result.enoughData ? 'small' : 'small warning-text'}>{result.message}</p>
          <p className="muted small">Based on the last year of saved data. A past pattern is not a prediction.</p>
        </>
      )}
    </section>
  )
}
