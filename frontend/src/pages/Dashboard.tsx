import { useState } from 'react'
import { addTicker, getAlerts, getStatus, getWatchlist, logout, markAlertsRead, removeTicker } from '../api/endpoints'
import { AlertsMenu } from '../components/AlertsMenu'
import { Footer } from '../components/Footer'
import { Logo } from '../components/Logo'
import { Watchlist } from '../components/Watchlist'
import type { Me } from '../api/types'
import { useLoad } from '../lib/useLoad'
import { TickerDetail } from './TickerDetail'

interface Props {
  me: Me
  onLoggedOut: () => void
}

export function Dashboard({ me, onLoggedOut }: Props) {
  // Poll the watchlist so new prices and "last updated" times show up on their own.
  const watchlist = useLoad(getWatchlist, [], 15000)
  const alerts = useLoad(getAlerts, [], 30000)
  const status = useLoad(getStatus, [])

  const [chosen, setChosen] = useState<string | null>(null)
  const [selectedDate, setSelectedDate] = useState<string | null>(null)

  const entries = watchlist.data ?? []
  const selected = entries.find((e) => e.symbol === chosen) ?? entries[0]

  async function handleAdd(symbol: string) {
    const added = await addTicker(symbol)
    setChosen(added.symbol)
    setSelectedDate(null)
    watchlist.reload()
  }

  async function handleRemove(symbol: string) {
    await removeTicker(symbol)
    if (chosen === symbol) setChosen(null)
    watchlist.reload()
  }

  async function handleLogout() {
    await logout()
    onLoggedOut()
  }

  return (
    <div className="app">
      <header className="topbar">
        <Logo />
        {status.data && (
          <div className="status-pills">
            <span className="pill">{status.data.marketData}</span>
            <span className="pill">{status.data.scoring}</span>
            {status.data.aiCallsLeftThisHour !== null && (
              <span className="pill" title="Claude calls are capped per hour. Saved sample scores are used after that.">
                {status.data.aiCallsLeftThisHour} AI calls left this hour
              </span>
            )}
          </div>
        )}
        <div className="topbar-right">
          <AlertsMenu
            alerts={alerts.data ?? []}
            onOpen={() => markAlertsRead().then(alerts.reload)}
            onSelect={(symbol, date) => {
              setChosen(symbol)
              setSelectedDate(date)
            }}
          />
          {me.isDemo ? (
            <span className="pill demo-pill" title="Your changes are cleared every night.">
              Demo account
            </span>
          ) : (
            <span className="muted small user">{me.email}</span>
          )}
          <button className="ghost" onClick={handleLogout}>
            {me.isDemo ? 'Exit demo' : 'Log out'}
          </button>
        </div>
      </header>

      <div className="layout">
        <aside>
          <Watchlist
            entries={entries}
            selected={selected?.symbol ?? null}
            onSelect={(symbol) => {
              setChosen(symbol)
              setSelectedDate(null)
            }}
            onAdd={handleAdd}
            onRemove={handleRemove}
          />
        </aside>

        <main>
          {watchlist.error && <div className="notice">{watchlist.error}</div>}
          {selected ? (
            <TickerDetail key={selected.symbol} entry={selected} selectedDate={selectedDate} onSelectDate={setSelectedDate} />
          ) : (
            !watchlist.loading && <Welcome />
          )}
        </main>
      </div>

      <Footer status={status.data} />
    </div>
  )
}

function Welcome() {
  return (
    <section className="card welcome">
      <h2>Add your first ticker</h2>
      <p className="muted">
        MarketPulse reads the news about each stock, scores every headline from -1 to +1, and draws that score next to
        the price so you can see whether the news moved it.
      </p>
      <p className="muted">With the sample data, try ZPHR, QWNT, BLTX, VXLA, MRWD, FJRD, KRVO or HYVN.</p>
    </section>
  )
}
