import type { SignalEntry } from '../api/types'
import { formatScore } from './format'

export const SIGNAL_LABELS: Record<SignalEntry['type'], string> = {
  SentimentDrop: 'Sentiment drop',
  PriceMove: 'Big price move',
  NewsSpike: 'News spike',
}

// The three numbers behind each signal, labelled for its type.
export function signalNumbers(signal: SignalEntry): { label: string; value: string }[] {
  switch (signal.type) {
    case 'SentimentDrop':
      return [
        { label: 'Today', value: formatScore(signal.value) },
        { label: '7-day average', value: formatScore(signal.baseline) },
        { label: 'Alert at a drop of', value: signal.threshold.toFixed(2) },
      ]
    case 'PriceMove':
      return [
        { label: 'Move', value: `${signal.value > 0 ? '+' : ''}${signal.value.toFixed(1)}%` },
        { label: 'Previous close', value: signal.baseline.toFixed(2) },
        { label: 'Alert above', value: `${signal.threshold}%` },
      ]
    case 'NewsSpike':
      return [
        { label: 'Headlines', value: String(signal.value) },
        { label: 'Normal per day', value: signal.baseline.toFixed(1) },
        { label: 'Alert at', value: signal.threshold.toFixed(1) },
      ]
  }
}
