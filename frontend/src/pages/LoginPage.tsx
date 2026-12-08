import { useState, type FormEvent } from 'react'
import { ApiError } from '../api/client'
import { login, register } from '../api/endpoints'
import { Footer } from '../components/Footer'
import { Logo } from '../components/Logo'

export function LoginPage({ onLoggedIn }: { onLoggedIn: () => void }) {
  const [mode, setMode] = useState<'login' | 'register'>('login')
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      if (mode === 'register') {
        await register(email, password)
      }
      await login(email, password)
      onLoggedIn()
    } catch (e) {
      if (e instanceof ApiError && e.status === 401) {
        setError('Wrong email or password, or the account is locked for a few minutes.')
      } else {
        setError(e instanceof Error ? e.message : 'Something went wrong.')
      }
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <main className="login-card card">
        <Logo />
        <p className="muted">Track stocks, score the news about them, and see whether the news moved the price.</p>

        <form onSubmit={handleSubmit} className="login-form">
          <label>
            Email
            <input type="email" autoComplete="email" required value={email} onChange={(e) => setEmail(e.target.value)} />
          </label>
          <label>
            Password
            <input
              type="password"
              autoComplete={mode === 'login' ? 'current-password' : 'new-password'}
              required
              minLength={8}
              value={password}
              onChange={(e) => setPassword(e.target.value)}
            />
          </label>
          {mode === 'register' && (
            <p className="muted small">At least 8 characters with an upper case letter, a lower case letter, a number and a symbol.</p>
          )}
          {error && <p className="form-error" role="alert">{error}</p>}
          <button type="submit" className="primary" disabled={busy}>
            {busy ? 'Please wait' : mode === 'login' ? 'Log in' : 'Create account'}
          </button>
        </form>

        <button className="link" onClick={() => setMode(mode === 'login' ? 'register' : 'login')}>
          {mode === 'login' ? 'New here? Create an account' : 'Already have an account? Log in'}
        </button>
      </main>
      <Footer />
    </div>
  )
}
