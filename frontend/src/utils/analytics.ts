import type { LinkResponse } from '../types/links'

export const ranges = [7, 30, 90] as const
export type RangeDays = typeof ranges[number]
export function selectedRange(value: string | null): RangeDays {
  return ranges.find(days => String(days) === value) ?? 7
}
export type DailyClicks = { date: string; clicks: number }
export type Analytics = {
  totalClicks: number
  clicksToday: number
  dailyClicks: DailyClicks[]
  topLinks: { id: number; title: string | null; shortCode: string; clicks: number }[]
  link: LinkResponse | null
}

export function analyticsPath(days: RangeDays, id?: string) {
  const endpoint = id === undefined ? 'analytics/overview' : `links/${id}/analytics`
  return `${endpoint}?days=${days}`
}

const utcLabel = new Intl.DateTimeFormat('en-US', { month: 'short', day: 'numeric', timeZone: 'UTC' })
export function formatDay(date: string) {
  return utcLabel.format(new Date(date + 'T00:00:00Z'))
}

export function chartDomain(maximum: number) {
  return [0, Math.max(1, Math.ceil(maximum * 1.1))]
}
