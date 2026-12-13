import { ChartNoAxesColumn, Copy, Pencil, Power, Trash2 } from 'lucide-react'
import { Link, useLocation } from 'react-router'
import type { LinkResponse } from '../types/links'
import type { DialogState } from './LinkDialog'

type Props = {
  links: LinkResponse[]
  open: (dialog: DialogState) => void
  toggle: (link: LinkResponse) => void
  notify: (message: string) => void
  busy: boolean
}

const formatDate = new Intl.DateTimeFormat(undefined, { month: 'short', day: 'numeric', year: 'numeric' })

function DateCell({ value }: { value: string | null }) {
  if (!value) return <>Never</>
  const date = new Date(value)
  return <time dateTime={value} title={date.toLocaleString()}>{formatDate.format(date)}</time>
}

export function LinkTable({ links, open, toggle, notify, busy }: Props) {
  const { search } = useLocation()
  async function copy(url: string) {
    try {
      await navigator.clipboard.writeText(url)
      notify('Short link copied')
    } catch {
      notify('Clipboard unavailable. Select and copy the link manually.')
    }
  }

  return (
    <table className="links w-full table-fixed text-left text-sm" aria-label="Your links">
      <thead><tr>
        <th>Link</th><th className="w-[23%]">Short URL</th><th className="w-[8%]">Clicks</th>
        <th className="w-[14%]">Created</th><th className="w-[14%]">Expires</th>
        <th className="w-[12%]">Status</th><th className="w-[138px] text-right">Actions</th>
      </tr></thead>
      <tbody>{links.map(link => {
        const action = link.isActive ? 'Disable' : 'Enable'
        return (
          <tr key={link.id}>
            <td className="identity">
              <Link className="block truncate font-semibold hover:text-accent hover:underline" title={link.title ?? undefined}
                to={`/dashboard/links/${link.id}${search}`}>{link.title || URL.parse(link.originalUrl)?.hostname || link.shortCode}</Link>
              <div className="mt-1 truncate text-xs text-muted" title={link.originalUrl}>{link.originalUrl}</div>
            </td>
            <td className="short">
              <div className="flex min-w-0 items-center gap-1">
                <a className="min-w-0 font-medium text-accent hover:underline" href={link.shortUrl} title={link.shortUrl}
                  target="_blank" rel="noreferrer">{link.shortUrl.replace(/^https?:\/\//, '')}</a>
                <button className="icon-btn" title="Copy short URL" aria-label={`Copy ${link.shortCode}`}
                  onClick={() => copy(link.shortUrl)}><Copy size={15} /></button>
              </div>
            </td>
            <td className="font-semibold tabular-nums"><span>Clicks</span>
              <Link className="inline-flex items-center gap-1 text-accent hover:underline" to={`/dashboard/links/${link.id}${search}`}
                aria-label={`Analytics for ${link.shortCode}, ${link.clickCount} clicks`}>
                <ChartNoAxesColumn size={15} />{link.clickCount.toLocaleString()}
              </Link>
            </td>
            <td><span>Created</span><DateCell value={link.createdAt} /></td>
            <td><span>Expires</span><DateCell value={link.expiresAt} /></td>
            <td className="status"><div className={`badge ${link.status}`}>{link.status}</div></td>
            <td className="actions">
              <div className="flex justify-end">
                <button title="Edit link" aria-label={`Edit ${link.shortCode}`} className="icon-btn"
                  disabled={busy} onClick={() => open({ kind: 'edit', link })}><Pencil size={16} /></button>
                <button title={action + ' link'} aria-label={`${action} ${link.shortCode}`} className="icon-btn"
                  disabled={busy} onClick={() => toggle(link)}><Power size={17} /></button>
                <button title="Delete link" aria-label={`Delete ${link.shortCode}`} className="icon-btn danger"
                  disabled={busy} onClick={() => open({ kind: 'delete', link })}><Trash2 size={16} /></button>
              </div>
            </td>
          </tr>
        )
      })}</tbody>
    </table>
  )
}
