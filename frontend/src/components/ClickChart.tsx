import { Area, AreaChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { chartDomain, formatDay, type DailyClicks } from '../utils/analytics'

export default function ClickChart({ data }: { data: DailyClicks[] }) {
  return (
    <div className="mt-4 h-48 min-w-0 text-xs sm:h-52" role="group" aria-label="Recorded clicks by UTC date">
      <ResponsiveContainer width="100%" height="100%">
        <AreaChart data={data} margin={{ top: 10, right: 16, bottom: 0, left: 0 }}>
          <defs>
            <linearGradient id="clickFill" x1="0" y1="0" x2="0" y2="1">
              <stop offset="0%" stopColor="var(--accent)" stopOpacity={0.24} />
              <stop offset="100%" stopColor="var(--accent)" stopOpacity={0.01} />
            </linearGradient>
          </defs>
          <CartesianGrid stroke="var(--line)" vertical={false} strokeDasharray="4 4" />
          <XAxis dataKey="date" axisLine={false} tickLine={false} tickMargin={9}
            tickFormatter={formatDay} minTickGap={22} interval="preserveStartEnd" stroke="var(--muted)" />
          <YAxis allowDecimals={false} width="auto" tickMargin={10} tickLine={false} axisLine={false}
            stroke="var(--muted)" domain={[0, (max: number) => chartDomain(max)[1]]} />
          <Tooltip labelFormatter={label => formatDay(String(label)) + ' UTC'}
            contentStyle={{ backgroundColor: 'var(--surface)', border: '1px solid var(--line)', borderRadius: 10 }}
            cursor={{ stroke: 'var(--accent)', strokeDasharray: '4 4' }} />
          <Area type="linear" dataKey="clicks" name="Clicks" stroke="var(--accent)" strokeWidth={2.5}
            fill="url(#clickFill)" isAnimationActive={false} activeDot={{ r: 5 }}
            dot={data.length === 7 ? { r: 3, fill: 'var(--surface)' } : false} />
        </AreaChart>
      </ResponsiveContainer>
    </div>
  )
}
