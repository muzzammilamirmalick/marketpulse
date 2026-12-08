// These match the records in backend/MarketPulse.Api/Controllers/ApiModels.cs.

export interface WatchlistEntry {
  symbol: string
  name: string
  lastClose: number | null
  changePercent: number | null
  latestSentiment: number | null
  pricesUpdatedAtUtc: string | null
  newsUpdatedAtUtc: string | null
  lastError: string | null
}

export interface ChartPoint {
  date: string
  close: number
  sentiment: number | null
  headlineCount: number
}

export interface NewsEntry {
  id: number
  headline: string
  source: string
  url: string
  publishedAtUtc: string
  score: number | null
  reason: string | null
  scoredBy: string | null
}

export interface SummaryEntry {
  date: string
  text: string
  headlineCount: number
  averageScore: number
  updatedAtUtc: string
}

export interface SignalEntry {
  id: number
  date: string
  type: 'SentimentDrop' | 'PriceMove' | 'NewsSpike'
  message: string
  value: number
  baseline: number
  threshold: number
}

export interface CorrelationResult {
  positiveDays: number
  followedByRise: number
  riseRate: number | null
  allDays: number
  baselineRiseRate: number | null
  enoughData: boolean
  message: string
}

export interface AlertEntry {
  id: number
  symbol: string
  date: string
  type: SignalEntry['type']
  message: string
  isRead: boolean
  emailSent: boolean
  createdAtUtc: string
}

export interface StatusEntry {
  marketData: string
  scoring: string
  emailAlerts: boolean
  demoEnabled: boolean
  aiCallsLeftThisHour: number | null
}

export interface Me {
  email: string
  isDemo: boolean
}

export type ChartRange = '1M' | '3M' | '1Y'
