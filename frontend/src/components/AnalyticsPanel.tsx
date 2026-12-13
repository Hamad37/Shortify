import { lazy, Suspense } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { ArrowUpRight, ChartNoAxesColumn, RefreshCw } from 'lucide-react'
import { request } from '../api/links'
import { analyticsPath, ranges, selectedRange, type Analytics } from '../utils/analytics'
import type { LinkResponse } from '../types/links'

const ClickChart = lazy(() => import('./ClickChart'))

function LinkDetails({ link }: { link: LinkResponse }) {
  return (
    <section className="mb-6 rounded-2xl border border-line bg-surface p-5 shadow-xs sm:p-6">
      <div className="flex flex-wrap items-center gap-3">
        <h2 className="break-all text-xl font-semibold tracking-tight">{link.title || link.shortCode}</h2>
        <span className={`badge ${link.status}`}>{link.status}</span>
      </div>
      <a href={link.shortUrl} target="_blank" rel="noreferrer"
        className="mt-3 inline-block break-all text-sm font-medium text-accent hover:underline">
        {link.shortUrl}<ArrowUpRight className="ml-1 inline" size={15} />
      </a>
      <p className="mt-1 break-all text-sm text-muted">{link.originalUrl}</p>
      <dl className="mt-5 flex flex-wrap gap-x-12 gap-y-3 border-t border-line pt-4 text-sm">
        <div><dt className="text-muted">Created</dt><dd>{new Date(link.createdAt).toLocaleString()}</dd></div>
        <div><dt className="text-muted">Expires</dt><dd>{link.expiresAt ? new Date(link.expiresAt).toLocaleString() : 'Never'}</dd></div>
        <div><dt className="text-muted">Lifetime clicks</dt><dd>{link.clickCount.toLocaleString()}</dd></div>
      </dl>
    </section>
  )
}

function TopLinks({ links }: { links: Analytics['topLinks'] }) {
  const [params] = useSearchParams()
  return (
    <section className="min-w-0 rounded-2xl border border-line bg-surface p-5 shadow-xs sm:p-6">
      <h2 className="text-lg font-semibold tracking-tight">Top links</h2>
      <ol className="mt-3 divide-y divide-line">
        {links.map((link, index) => (
          <li key={link.id}>
            <Link to={`/dashboard/links/${link.id}?days=${selectedRange(params.get('days'))}`} className="flex items-center gap-3 py-3 text-sm hover:text-accent">
              <span className="grid size-7 shrink-0 place-items-center rounded-lg bg-tint text-xs font-semibold text-accent">{index + 1}</span>
              <span className="min-w-0 flex-1">
                <span className="block truncate font-medium">{link.title || '/' + link.shortCode}</span>
                {link.title && <span className="block truncate text-xs text-muted">/{link.shortCode}</span>}
              </span>
              <span className="font-semibold tabular-nums">{link.clicks.toLocaleString()}<span className="sr-only"> clicks</span></span>
              <ArrowUpRight size={15} className="text-muted" />
            </Link>
          </li>
        ))}
      </ol>
      {!links.length && <p className="mt-6 text-sm text-muted">Links appear here after a recorded click in this period.</p>}
    </section>
  )
}

export function AnalyticsPanel({ id }: { id?: string }) {
  const [params, setParams] = useSearchParams()
  const days = selectedRange(params.get('days'))
  const { data, error, isFetching, refetch } = useQuery({
    queryKey: ['links', 'analytics', id ?? 'overview', days],
    queryFn: ({ signal }) => request<Analytics>(analyticsPath(days, id), 'GET', undefined, signal),
  })

  return (
    <section aria-label="Click analytics" className="mt-7">
      {!error && data?.link && <LinkDetails link={data.link} />}
      <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <h2 className="text-lg font-semibold tracking-tight">Click activity</h2>
        <div className="flex items-center gap-2">
          <button className="icon-btn" aria-label="Refresh analytics" disabled={isFetching} onClick={() => refetch()}>
            <RefreshCw size={16} className={isFetching ? 'animate-spin' : ''} />
          </button>
          <select className="control" aria-label="Analytics date range" value={days}
            onChange={event => setParams({ days: event.target.value }, { replace: true })}>
            {ranges.map(range => <option key={range} value={range}>Last {range} days</option>)}
          </select>
        </div>
      </div>
      {error ? <div className="rounded-xl border border-line bg-surface p-6 text-center" role="alert">
        <p className="error">{error.message}</p>
        <button className="mt-2 text-sm font-medium text-accent" onClick={() => refetch()}>Retry</button>
      </div> : !data ? <div className="skeleton h-64" role="status"><span className="sr-only">Loading analytics</span></div> :
        <div className={id ? '' : 'grid gap-5 lg:grid-cols-[minmax(0,2fr)_minmax(280px,1fr)]'}>
          <div className="min-w-0 rounded-2xl border border-line bg-surface p-5 shadow-xs sm:p-6">
            <div className="flex gap-8 text-sm font-medium text-muted">
              <div>Total clicks<strong className="block text-2xl font-semibold text-accent">{data.totalClicks.toLocaleString()}</strong></div>
              <div>Today (UTC)<strong className="block text-2xl font-semibold">{data.clicksToday.toLocaleString()}</strong></div>
            </div>
            {data.totalClicks > 0 ?
              <Suspense fallback={<div className="skeleton mt-4 h-48" />}><ClickChart data={data.dailyClicks} /></Suspense>
              : <div className="grid h-36 content-center justify-items-center gap-2 text-sm text-muted">
                <ChartNoAxesColumn size={24} className="text-accent" />No clicks in this period
              </div>}
            <p className="mt-4 text-xs leading-relaxed text-muted">
              UTC days · Clicks count recorded redirects, including repeat visits and automated traffic.
            </p>
          </div>
          {!id && <TopLinks links={data.topLinks} />}
        </div>}
    </section>
  )
}
