import { useState } from 'react'
import { demoLogin, getStatus } from '../api/endpoints'
import { Footer } from '../components/Footer'
import { LoginForm } from '../components/LoginForm'
import { Logo } from '../components/Logo'
import { useLoad } from '../lib/useLoad'

const SCREENSHOTS = [
  { src: '/screenshots/dashboard.png', caption: 'Price and daily news sentiment on one chart' },
  { src: '/screenshots/headlines.png', caption: 'Click a day to see its scored headlines' },
  { src: '/screenshots/signals.png', caption: 'Plain-rule signals with the numbers behind them' },
]

const STACK = [
  'ASP.NET Core 10',
  'C#',
  'Entity Framework Core',
  'PostgreSQL',
  'BackgroundService',
  'Claude API',
  'React',
  'TypeScript',
  'Vite',
  'Recharts',
  'xUnit',
  'Vitest',
  'GitHub Actions',
  'Azure App Service',
]

export function LandingPage({ onLoggedIn }: { onLoggedIn: () => void }) {
  const status = useLoad(getStatus, [])
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // Show the button until we know the demo is off, so it is there on first paint.
  const demoEnabled = status.data?.demoEnabled ?? true

  async function startDemo() {
    setBusy(true)
    setError(null)
    try {
      await demoLogin()
      onLoggedIn()
    } catch (e) {
      setError(e instanceof Error ? e.message : 'The demo could not start.')
      setBusy(false)
    }
  }

  return (
    <div className="landing">
      <header className="landing-top">
        <Logo />
        <a className="link" href="#login">
          Log in
        </a>
      </header>

      <section className="hero">
        <h1>See whether the news moved the stock.</h1>
        <p className="hero-text">
          MarketPulse reads the news about each stock, scores every headline from -1 to +1 with Claude, and draws that
          score next to the price.
        </p>
        {demoEnabled && (
          <div className="hero-actions">
            <button className="primary big" onClick={startDemo} disabled={busy}>
              {busy ? 'Opening the demo' : 'Try the demo'}
            </button>
            <span className="muted small">No sign-up needed. All companies and prices are made up.</span>
          </div>
        )}
        {error && (
          <p className="form-error" role="alert">
            {error}
          </p>
        )}
      </section>

      <section className="shots" aria-label="Screenshots">
        {SCREENSHOTS.map((shot) => (
          <figure key={shot.src}>
            <img src={shot.src} alt={shot.caption} loading="lazy" />
            <figcaption className="muted small">{shot.caption}</figcaption>
          </figure>
        ))}
      </section>

      <section className="stack" aria-label="Tech stack">
        <h2>Built with</h2>
        <ul>
          {STACK.map((item) => (
            <li key={item} className="pill">
              {item}
            </li>
          ))}
        </ul>
      </section>

      <section id="login" className="login-section">
        <LoginForm onLoggedIn={onLoggedIn} />
      </section>

      <Footer />
    </div>
  )
}
