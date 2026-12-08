import { formatScore, toneOf } from '../lib/format'

// Green for positive, grey for neutral, red for negative.
export function ScoreBadge({ score }: { score: number | null }) {
  if (score === null) {
    return <span className="badge neutral" title="Waiting to be scored">pending</span>
  }
  return (
    <span className={`badge ${toneOf(score)}`} title="Score from -1 (very negative) to +1 (very positive)">
      {formatScore(score)}
    </span>
  )
}
