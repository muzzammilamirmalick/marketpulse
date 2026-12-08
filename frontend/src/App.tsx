import { useEffect, useState } from 'react'
import { getMe } from './api/endpoints'
import { Dashboard } from './pages/Dashboard'
import { LoginPage } from './pages/LoginPage'

// undefined while we check the login cookie, null when signed out.
type Session = { email: string } | null | undefined

// Shows the dashboard when signed in and the login page otherwise.
export default function App() {
  const [session, setSession] = useState<Session>(undefined)

  function checkLogin() {
    getMe()
      .then((me) => setSession(me))
      .catch(() => setSession(null))
  }

  useEffect(checkLogin, [])

  if (session === undefined) return null
  if (session === null) return <LoginPage onLoggedIn={checkLogin} />
  return <Dashboard email={session.email} onLoggedOut={() => setSession(null)} />
}
