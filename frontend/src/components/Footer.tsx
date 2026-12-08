import type { StatusEntry } from '../api/types'

export function Footer({ status }: { status?: StatusEntry }) {
  return (
    <footer className="footer">
      <strong>For learning and demo use. Not financial advice.</strong>
      {status && (
        <span className="muted">
          Data: {status.marketData}. Scoring: {status.scoring}.
        </span>
      )}
    </footer>
  )
}
