import { useEffect, useState } from 'react'
import { useMutation, useQueries, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowDownUp, ChevronLeft, ChevronRight, CircleCheck, CirclePause, Clock3, Link2, Plus, Search, X } from 'lucide-react'
import { deleteLink, listLinks, updateLink } from '../api/links'
import { LinkDialog, type DialogState } from '../components/LinkDialog'
import { LinkTable } from '../components/LinkTable'
import type { LinkPage, LinkPatch, LinkQuery, LinkResponse } from '../types/links'
import './dashboard.css'
import { AnalyticsPanel } from '../components/AnalyticsPanel'

const initial: LinkQuery = { page: 1, pageSize: 10, search: '', status: '', sortBy: 'createdAt', sortOrder: 'desc' }
const summaries = [
  { status: '', label: 'All links', Icon: Link2 },
  { status: 'active', label: 'Active', Icon: CircleCheck },
  { status: 'disabled', label: 'Disabled', Icon: CirclePause },
  { status: 'expired', label: 'Expired', Icon: Clock3 },
] as const

export function DashboardPage() {
  const client = useQueryClient()
  const [query, setQuery] = useState(initial)
  const [search, setSearch] = useState('')
  const [dialog, setDialog] = useState<DialogState | null>(null)
  const [notice, notify] = useState('')
  const counts = useQueries({ queries: summaries.map(({ status }) => ({
    queryKey: ['links', 'count', status],
    queryFn: ({ signal }: { signal: AbortSignal }) => listLinks({ status, pageSize: 1 }, signal),
    select: (page: LinkPage) => page.totalCount,
  })) })
  const list = useQuery({
    queryKey: ['links', 'list', query],
    queryFn: ({ signal }) => listLinks(query, signal),
  })
  const total = list.data?.totalCount ?? 0
  const pages = Math.max(1, Math.ceil(total / query.pageSize))
  const filtered = !!(query.search || query.status)

  useEffect(() => {
    const timer = setTimeout(() => {
      setQuery(current => current.search === search.trim() ? current : { ...current, search: search.trim(), page: 1 })
    }, 300)
    return () => clearTimeout(timer)
  }, [search])

  // Deleting the final row can remove the current page.
  if (list.data && query.page > pages) setQuery({ ...query, page: pages })

  useEffect(() => {
    if (!notice) return
    const timer = setTimeout(() => notify(''), 3500)
    return () => clearTimeout(timer)
  }, [notice])

  function reset() {
    setSearch('')
    setQuery(initial)
  }

  const change = useMutation({
    mutationFn: async ({ link, patch }: { link: LinkResponse; patch?: LinkPatch }) => {
      if (patch) await updateLink(link.id, patch)
      else await deleteLink(link.id)
    },
    onSuccess: (_, { patch }) => {
      setDialog(null)
      notify(!patch ? 'Link deleted' : patch.isActive === undefined ? 'Changes saved'
        : patch.isActive ? 'Link enabled' : 'Link disabled')
      void client.invalidateQueries({ queryKey: ['links'] })
    },
    onError: error => {
      if (!dialog) notify(error.message)
    },
  })

  function open(state: DialogState) {
    change.reset()
    setDialog(state)
  }

  return (
    <main className="dashboard mx-auto max-w-[1184px] px-5 pt-8 pb-16 sm:px-10 sm:pt-12">
      <div className="flex items-center justify-between gap-3">
        <h1 className="text-[28px] font-bold tracking-[-.045em] sm:text-4xl">Dashboard</h1>
        <button className="primary" onClick={() => open({ kind: 'create' })}><Plus size={18} />New link</button>
      </div>
      <section aria-label="Filter links by status" className="mt-7 grid grid-cols-2 gap-3 sm:grid-cols-4 sm:gap-4">
        {summaries.map(({ status, label, Icon }, i) => (
          <button key={status} className="summary" aria-pressed={query.status === status}
            onClick={() => setQuery({ ...query, status, page: 1 })}>
            <span className={`metric ${status}`}><Icon size={20} /></span>
            <span>
              <span className="block text-[13px] font-medium text-muted">{label}</span>
              <span className="block text-2xl font-semibold tracking-tight tabular-nums">
                {counts[i].isPending ? <span className="skeleton mt-1 block h-7 w-10" /> : counts[i].data?.toLocaleString() ?? '—'}
              </span>
            </span>
          </button>
        ))}
      </section>
      {counts.some(count => count.isError) && <p className="error mt-3">Some totals are unavailable. <button
        className="underline" onClick={() => counts.forEach(count => { if (count.isError) void count.refetch() })}>Retry</button></p>}
      <AnalyticsPanel />
      <section className="mt-7 overflow-hidden rounded-2xl border border-line bg-surface shadow-xs">
        <div className="flex flex-wrap items-center justify-between gap-3 p-4 sm:p-5">
          <h2 className="text-lg font-semibold tracking-tight">Your links</h2>
          <div className="flex w-full flex-wrap gap-2 sm:w-auto">
            <label className="control min-w-0 flex-1 sm:w-64 sm:flex-none">
              <Search size={17} className="shrink-0 text-muted" />
              <input type="search" placeholder="Search links…" aria-label="Search links" value={search}
                onChange={event => setSearch(event.target.value)} className="w-full min-w-0 outline-none" />
            </label>
            <label className="control">
              <ArrowDownUp size={15} className="text-muted" />
              <select aria-label="Sort links" value={query.sortBy + '-' + query.sortOrder}
                onChange={event => {
                  const [sortBy, sortOrder] = event.target.value.split('-') as [LinkQuery['sortBy'], LinkQuery['sortOrder']]
                  setQuery({ ...query, sortBy, sortOrder, page: 1 })
                }}>
                <option value="createdAt-desc">Newest first</option>
                <option value="createdAt-asc">Oldest first</option>
                <option value="clickCount-desc">Most clicks</option>
                <option value="clickCount-asc">Fewest clicks</option>
              </select>
            </label>
          </div>
        </div>
        {list.isPending ? <div role="status" className="grid gap-4 border-t border-line p-5">
          <span className="sr-only">Loading links</span>
          {[1, 2, 3, 4].map(n => <div key={n} className="skeleton h-12" />)}
        </div> : list.isError ? <div role="alert" className="p-10 text-center">
          <p className="error mb-3">{list.error.message}</p>
          <button className="control mx-auto" onClick={() => list.refetch()}>Retry</button>
        </div> : !total ? <div className="border-t border-line px-5 py-16 text-center">
          <Link2 className="mx-auto mb-4 size-12 rounded-2xl bg-tint p-3 text-accent" />
          <h3 className="font-semibold">{filtered ? 'No matching links' : 'No links yet'}</h3>
          <p className="mt-2 text-sm text-muted">{filtered ? 'Try a different search or status.' : 'Create a short link to manage it here.'}</p>
          <button className="mt-4 text-sm font-semibold text-accent hover:underline"
            onClick={filtered ? reset : () => open({ kind: 'create' })}>{filtered ? 'Clear filters' : 'Create your first link'}</button>
        </div> : <>
          <LinkTable links={list.data.items} open={open} busy={change.isPending} notify={notify}
            toggle={link => change.mutate({ link, patch: { isActive: !link.isActive } })} />
          <div className="flex flex-wrap items-center justify-between gap-3 border-t border-line px-4 py-3 text-sm text-muted">
            <label>Rows <select aria-label="Rows per page" value={query.pageSize}
              onChange={event => setQuery({ ...query, page: 1, pageSize: Number(event.target.value) })}>
              {[5, 10, 25, 50].map(size => <option key={size}>{size}</option>)}
            </select></label>
            <div className="flex items-center gap-2">
              <span>{(query.page - 1) * query.pageSize + 1}–{Math.min(query.page * query.pageSize, total)} of {total}</span>
              <button className="icon-btn" disabled={query.page <= 1} aria-label="Previous page"
                onClick={() => setQuery({ ...query, page: query.page - 1 })}><ChevronLeft size={18} /></button>
              <button className="icon-btn" disabled={query.page >= pages} aria-label="Next page"
                onClick={() => setQuery({ ...query, page: query.page + 1 })}><ChevronRight size={18} /></button>
            </div>
          </div>
        </>}
      </section>
      {dialog && <LinkDialog state={dialog} close={() => setDialog(null)} busy={change.isPending}
        onCreated={reset} error={change.error?.message} save={(link, patch) => change.mutate({ link, patch })} />}
      {notice && <div role="status" className="reveal fixed bottom-6 left-1/2 flex max-w-[92%] -translate-x-1/2 items-center gap-4 rounded-xl bg-slate-900 px-5 py-3 text-sm text-white shadow-lg ring-1 ring-white/20">
        {notice}<button aria-label="Dismiss" onClick={() => notify('')}><X size={16} /></button>
      </div>}
    </main>
  )
}
