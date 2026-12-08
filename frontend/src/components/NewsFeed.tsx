import type { NewsEntry } from '../api/types'
import { formatDate } from '../lib/format'
import { ScoreBadge } from './ScoreBadge'

interface Props {
  news: NewsEntry[] | undefined
  selectedDate: string | null
  onClearDate: () => void
}

export function NewsFeed({ news, selectedDate, onClearDate }: Props) {
  return (
    <section className="card">
      <div className="card-header">
        <h2>{selectedDate ? `Headlines on ${formatDate(selectedDate)}` : 'Latest headlines'}</h2>
        {selectedDate && (
          <button className="link" onClick={onClearDate}>
            Show latest
          </button>
        )}
      </div>

      {news === undefined && <p className="muted">Loading headlines</p>}
      {news?.length === 0 && <p className="muted">No headlines for this {selectedDate ? 'day' : 'ticker yet'}.</p>}

      <ul className="news-list">
        {news?.map((item) => (
          <li key={item.id}>
            <ScoreBadge score={item.score} />
            <div>
              <a href={item.url} target="_blank" rel="noreferrer">
                {item.headline}
              </a>
              <div className="muted small">
                {item.source} · {formatTime(item.publishedAtUtc)}
              </div>
              {item.reason && <div className="reason">{item.reason}</div>}
              {item.scoredBy && <div className="muted tiny">Scored by {item.scoredBy}</div>}
            </div>
          </li>
        ))}
      </ul>
    </section>
  )
}

function formatTime(isoUtc: string): string {
  const date = new Date(isoUtc.endsWith('Z') ? isoUtc : `${isoUtc}Z`)
  return date.toLocaleString('en-US', { month: 'short', day: 'numeric', hour: 'numeric', minute: '2-digit' })
}
