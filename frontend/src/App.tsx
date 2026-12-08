import { useEffect, useState } from 'react'
import { getMe } from './api/endpoints'
import { Dashboard } from './pages/Dashboard'
import { LoginPage } from './pages/LoginPage'

// Shows the dashboard when signed in and the login page otherwise.
export default function App() {
  const [email, setEmail] = useState<string | null>(null)
  const [checking, setChecking] = useState(true)

  async function checkLogin() {
    try {
      const me = await getMe()
      setEmail(me.email)
    } catch {
      setEmail(null)
    } finally {
      setChecking(false)
    }
  }

  useEffect(() => {
    checkLogin()
  }, [])

  if (checking) return null
  if (!email) return <LoginPage onLoggedIn={checkLogin} />
  return <Dashboard email={email} onLoggedOut={() => setEmail(null)} />
}
