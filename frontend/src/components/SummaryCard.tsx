import type { SummaryEntry } from '../api/types'
import { formatDate } from '../lib/format'
import { ScoreBadge } from './ScoreBadge'

interface Props {
  summary: SummaryEntry | undefined
  error: string | null
}

export function SummaryCard({ summary, error }: Props) {
  return (
    <section className="card">
      <div className="card-header">
        <h2>Daily summary</h2>
        {summary && <ScoreBadge score={summary.averageScore} />}
      </div>
      {summary ? (
        <>
          <p className="summary-text">{summary.text}</p>
          <p className="muted small">
            {formatDate(summary.date)} · built from {summary.headlineCount} scored headline{summary.headlineCount === 1 ? '' : 's'}
          </p>
        </>
      ) : (
        <p className="muted">{error ? 'No summary for this day.' : 'Loading summary'}</p>
      )}
    </section>
  )
}
