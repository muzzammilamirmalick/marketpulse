import { request } from './client'
import type {
  AlertEntry,
  ChartPoint,
  ChartRange,
  CorrelationResult,
  Me,
  NewsEntry,
  SignalEntry,
  StatusEntry,
  SummaryEntry,
  WatchlistEntry,
} from './types'

const json = (body: unknown) => JSON.stringify(body)

// Account
export const register = (email: string, password: string) =>
  request<void>('/api/auth/register', { method: 'POST', body: json({ email, password }) })

export const login = (email: string, password: string) =>
  request<void>('/api/auth/login?useCookies=true', { method: 'POST', body: json({ email, password }) })

export const logout = () => request<void>('/api/account/logout', { method: 'POST' })

export const getMe = () => request<Me>('/api/account/me')

// Signs in as a fresh demo account. No sign-up needed.
export const demoLogin = () => request<void>('/api/demo/login', { method: 'POST' })

export const getStatus = () => request<StatusEntry>('/api/status')

// Watchlist
export const getWatchlist = () => request<WatchlistEntry[]>('/api/watchlist')

export const addTicker = (symbol: string) =>
  request<WatchlistEntry>('/api/watchlist', { method: 'POST', body: json({ symbol }) })

export const removeTicker = (symbol: string) =>
  request<void>(`/api/watchlist/${encodeURIComponent(symbol)}`, { method: 'DELETE' })

// One ticker
const stock = (symbol: string) => `/api/stocks/${encodeURIComponent(symbol)}`

export const getChart = (symbol: string, range: ChartRange) =>
  request<ChartPoint[]>(`${stock(symbol)}/chart?range=${range}`)

export const getNews = (symbol: string, date?: string) =>
  request<NewsEntry[]>(`${stock(symbol)}/news${date ? `?date=${date}` : ''}`)

export const getSummary = (symbol: string, date?: string) =>
  request<SummaryEntry>(`${stock(symbol)}/summary${date ? `?date=${date}` : ''}`)

export const getSignals = (symbol: string) => request<SignalEntry[]>(`${stock(symbol)}/signals`)

export const getCorrelation = (symbol: string) => request<CorrelationResult>(`${stock(symbol)}/correlation`)

// Alerts
export const getAlerts = () => request<AlertEntry[]>('/api/alerts')

export const markAlertsRead = () => request<void>('/api/alerts/read-all', { method: 'POST' })
