import {
  Bar,
  CartesianGrid,
  Cell,
  ComposedChart,
  Line,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import type { ChartPoint, ChartRange } from '../api/types'
import { formatDate, formatPrice, formatScore, formatShortDate } from '../lib/format'
import { buildChartRows, daysWithNews, priceDomain, type ChartRow } from './chartData'

const RANGES: ChartRange[] = ['1M', '3M', '1Y']

const TONE_COLORS = {
  positive: 'var(--positive)',
  neutral: 'var(--neutral)',
  negative: 'var(--negative)',
}

interface Props {
  points: ChartPoint[]
  range: ChartRange
  selectedDate: string | null
  onRangeChange: (range: ChartRange) => void
  onSelectDate: (date: string) => void
}

export function PriceChart({ points, range, selectedDate, onRangeChange, onSelectDate }: Props) {
  const rows = buildChartRows(points)

  return (
    <section className="card">
      <div className="card-header">
        <div>
          <h2>Price and news sentiment</h2>
          <p className="muted small">
            Line: daily close. Bars: average headline score that day. Click a day to see its headlines.
          </p>
        </div>
        <div className="segmented" role="group" aria-label="Chart range">
          {RANGES.map((r) => (
            <button key={r} className={r === range ? 'active' : ''} aria-pressed={r === range} onClick={() => onRangeChange(r)}>
              {r}
            </button>
          ))}
        </div>
      </div>

      {rows.length === 0 ? (
        <div className="empty-state chart-empty">
          No price data yet. The background job fetches it shortly after a ticker is added.
        </div>
      ) : (
        <>
          <div className="chart-wrap">
            <ResponsiveContainer width="100%" height={340}>
              <ComposedChart
                data={rows}
                margin={{ top: 8, right: 4, bottom: 0, left: 4 }}
                onClick={(state) => {
                  const index = Number(state?.activeTooltipIndex)
                  if (!Number.isNaN(index) && rows[index]) onSelectDate(rows[index].date)
                }}
                style={{ cursor: 'pointer' }}
              >
                <CartesianGrid stroke="var(--grid)" vertical={false} />
                <XAxis
                  dataKey="date"
                  tickFormatter={formatShortDate}
                  tick={{ fill: 'var(--muted)', fontSize: 12 }}
                  axisLine={{ stroke: 'var(--border)' }}
                  tickLine={false}
                  minTickGap={32}
                />
                <YAxis
                  yAxisId="price"
                  domain={priceDomain(points)}
                  tick={{ fill: 'var(--muted)', fontSize: 12 }}
                  axisLine={false}
                  tickLine={false}
                  width={56}
                />
                <YAxis
                  yAxisId="sentiment"
                  orientation="right"
                  domain={[-1, 1]}
                  ticks={[-1, -0.5, 0, 0.5, 1]}
                  tick={{ fill: 'var(--muted)', fontSize: 12 }}
                  axisLine={false}
                  tickLine={false}
                  width={40}
                />
                <ReferenceLine yAxisId="sentiment" y={0} stroke="var(--border)" />
                {selectedDate && <ReferenceLine yAxisId="price" x={selectedDate} stroke="var(--accent)" strokeDasharray="4 4" />}
                <Tooltip content={<ChartTooltip />} cursor={{ fill: 'rgba(255,255,255,0.04)' }} />
                <Bar yAxisId="sentiment" dataKey="sentiment" maxBarSize={10} radius={[2, 2, 2, 2]} isAnimationActive={false}>
                  {rows.map((row) => (
                    <Cell key={row.date} fill={TONE_COLORS[row.tone]} fillOpacity={row.date === selectedDate ? 1 : 0.75} />
                  ))}
                </Bar>
                <Line
                  yAxisId="price"
                  type="monotone"
                  dataKey="close"
                  stroke="var(--accent)"
                  strokeWidth={2}
                  dot={false}
                  activeDot={{ r: 4 }}
                  isAnimationActive={false}
                />
              </ComposedChart>
            </ResponsiveContainer>
          </div>
          <p className="muted small chart-foot">
            {daysWithNews(points)} of {points.length} trading days in this range have scored news.
          </p>
        </>
      )}
    </section>
  )
}

interface TooltipProps {
  active?: boolean
  payload?: { payload: ChartRow }[]
}

export function ChartTooltip({ active, payload }: TooltipProps) {
  if (!active || !payload || payload.length === 0) return null
  const row = payload[0].payload

  return (
    <div className="chart-tooltip">
      <div className="tooltip-date">{formatDate(row.date)}</div>
      <div>Close: {formatPrice(row.close)}</div>
      <div>
        Sentiment: {row.sentiment === null ? 'no news' : `${formatScore(row.sentiment)} from ${row.headlineCount} headline${row.headlineCount === 1 ? '' : 's'}`}
      </div>
    </div>
  )
}
