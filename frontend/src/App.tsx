import { useEffect, useState } from 'react'
import { getMe } from './api/endpoints'
import type { Me } from './api/types'
import { Dashboard } from './pages/Dashboard'
import { LandingPage } from './pages/LandingPage'

// undefined while we check the login cookie, null when signed out.
type Session = Me | null | undefined

// Shows the dashboard when signed in and the landing page otherwise.
export default function App() {
  const [session, setSession] = useState<Session>(undefined)

  function checkLogin() {
    getMe()
      .then((me) => setSession(me))
      .catch(() => setSession(null))
  }

  useEffect(checkLogin, [])

  if (session === undefined) return null
  if (session === null) return <LandingPage onLoggedIn={checkLogin} />
  return <Dashboard me={session} onLoggedOut={() => setSession(null)} />
}
