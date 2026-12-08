import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import * as api from '../api/endpoints'
import { LandingPage } from './LandingPage'

vi.mock('../api/endpoints')

describe('LandingPage', () => {
  beforeEach(() => {
    vi.mocked(api.getStatus).mockResolvedValue({
      marketData: 'Sample data',
      scoring: 'Saved sample scores',
      emailAlerts: false,
      demoEnabled: true,
      aiCallsLeftThisHour: null,
    })
  })

  it('explains the app and shows the screenshots and tech stack', () => {
    render(<LandingPage onLoggedIn={vi.fn()} />)

    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('See whether the news moved the stock.')
    expect(screen.getAllByRole('img')).toHaveLength(3)
    expect(screen.getByText('Claude API')).toBeInTheDocument()
    expect(screen.getByText('For learning and demo use. Not financial advice.')).toBeInTheDocument()
  })

  it('signs in as a demo user with one click', async () => {
    vi.mocked(api.demoLogin).mockResolvedValue(undefined)
    const onLoggedIn = vi.fn()
    render(<LandingPage onLoggedIn={onLoggedIn} />)

    await userEvent.click(screen.getByRole('button', { name: 'Try the demo' }))

    expect(api.demoLogin).toHaveBeenCalledOnce()
    expect(onLoggedIn).toHaveBeenCalledOnce()
  })

  it('shows an error if the demo cannot start', async () => {
    vi.mocked(api.demoLogin).mockRejectedValue(new Error('Too many requests. Please wait a minute and try again.'))
    render(<LandingPage onLoggedIn={vi.fn()} />)

    await userEvent.click(screen.getByRole('button', { name: 'Try the demo' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('Too many requests')
  })

  it('hides the demo button when the server has the demo turned off', async () => {
    vi.mocked(api.getStatus).mockResolvedValue({
      marketData: 'Alpha Vantage',
      scoring: 'Claude (claude-opus-5-5)',
      emailAlerts: false,
      demoEnabled: false,
      aiCallsLeftThisHour: 30,
    })
    render(<LandingPage onLoggedIn={vi.fn()} />)

    await vi.waitFor(() => expect(screen.queryByRole('button', { name: 'Try the demo' })).not.toBeInTheDocument())
  })
})
