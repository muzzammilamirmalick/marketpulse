import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import type { WatchlistEntry } from '../api/types'
import { Watchlist } from './Watchlist'

const zephyrline: WatchlistEntry = {
  symbol: 'ZPHR',
  name: 'Zephyrline',
  lastClose: 201.5,
  changePercent: 1.25,
  latestSentiment: 0.42,
  pricesUpdatedAtUtc: '2026-12-08T10:00:00',
  newsUpdatedAtUtc: '2026-12-08T10:00:00',
  lastError: null,
}

function setup(entries: WatchlistEntry[] = [zephyrline], onAdd = vi.fn().mockResolvedValue(undefined)) {
  const onRemove = vi.fn().mockResolvedValue(undefined)
  const onSelect = vi.fn()
  render(<Watchlist entries={entries} selected="ZPHR" onSelect={onSelect} onAdd={onAdd} onRemove={onRemove} />)
  return { onAdd, onRemove, onSelect, user: userEvent.setup() }
}

describe('Watchlist', () => {
  it('shows each ticker with price, change and sentiment', () => {
    setup()
    expect(screen.getByText('ZPHR')).toBeInTheDocument()
    expect(screen.getByText('201.50')).toBeInTheDocument()
    expect(screen.getByText('+1.25%')).toHaveClass('positive-text')
    expect(screen.getByText('+0.42')).toBeInTheDocument()
  })

  it('shows a friendly message when empty', () => {
    setup([])
    expect(screen.getByText(/watchlist is empty/i)).toBeInTheDocument()
  })

  it('adds a ticker in upper case and clears the box', async () => {
    const { onAdd, user } = setup()
    const input = screen.getByLabelText('Ticker symbol')

    await user.type(input, ' qwnt ')
    await user.click(screen.getByRole('button', { name: 'Add' }))

    expect(onAdd).toHaveBeenCalledWith('QWNT')
    expect(input).toHaveValue('')
  })

  it('rejects a badly formed symbol without calling the API', async () => {
    const { onAdd, user } = setup()

    await user.type(screen.getByLabelText('Ticker symbol'), '12$')
    await user.click(screen.getByRole('button', { name: 'Add' }))

    expect(onAdd).not.toHaveBeenCalled()
    expect(screen.getByRole('alert')).toHaveTextContent('Enter a ticker symbol like ZPHR.')
  })

  it('shows the error from the server when the ticker does not exist', async () => {
    const onAdd = vi.fn().mockRejectedValue(new Error('We could not find a ticker called ZZZZ.'))
    const { user } = setup([zephyrline], onAdd)

    await user.type(screen.getByLabelText('Ticker symbol'), 'ZZZZ')
    await user.click(screen.getByRole('button', { name: 'Add' }))

    expect(await screen.findByRole('alert')).toHaveTextContent('We could not find a ticker called ZZZZ.')
    expect(screen.getByLabelText('Ticker symbol')).toHaveValue('ZZZZ')
  })

  it('removes a ticker', async () => {
    const { onRemove, user } = setup()
    await user.click(screen.getByRole('button', { name: 'Remove ZPHR' }))
    expect(onRemove).toHaveBeenCalledWith('ZPHR')
  })

  it('selects a ticker when clicked', async () => {
    const { onSelect, user } = setup()
    await user.click(screen.getByText('Zephyrline'))
    expect(onSelect).toHaveBeenCalledWith('ZPHR')
  })
})
