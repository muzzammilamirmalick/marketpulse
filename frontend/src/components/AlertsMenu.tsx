import { useState } from 'react'
import type { AlertEntry } from '../api/types'
import { formatDate } from '../lib/format'

interface Props {
  alerts: AlertEntry[]
  onOpen: () => void
  onSelect: (symbol: string, date: string) => void
}

export function AlertsMenu({ alerts, onOpen, onSelect }: Props) {
  const [open, setOpen] = useState(false)
  const unread = alerts.filter((a) => !a.isRead).length

  function toggle() {
    if (!open && unread > 0) onOpen()
    setOpen(!open)
  }

  return (
    <div className="alerts">
      <button className="ghost" onClick={toggle} aria-expanded={open}>
        Alerts{unread > 0 && <span className="count">{unread}</span>}
      </button>
      {open && (
        <div className="alerts-panel">
          {alerts.length === 0 ? (
            <p className="muted small">No alerts yet. You get one when a signal fires for a ticker on your watchlist.</p>
          ) : (
            <ul>
              {alerts.map((alert) => (
                <li key={alert.id} className={alert.isRead ? '' : 'unread'}>
                  <button
                    onClick={() => {
                      onSelect(alert.symbol, alert.date)
                      setOpen(false)
                    }}
                  >
                    <strong>{alert.symbol}</strong> <span className="muted small">{formatDate(alert.date)}</span>
                    <span className="small">{alert.message}</span>
                    {alert.emailSent && <span className="muted small">Emailed</span>}
                  </button>
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}
