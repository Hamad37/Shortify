import { useLayoutEffect, useRef, useState, type FormEvent } from 'react'
import { Trash2, X } from 'lucide-react'
import { Field } from './Field'
import { ShortenForm } from './ShortenForm'
import type { LinkPatch, LinkResponse } from '../types/links'
import { validateLink } from '../utils/validation'
import { buildPatch, localDateTime } from '../utils/management'

export type DialogState = { kind: 'create' } | { kind: 'edit' | 'delete'; link: LinkResponse }

type Props = {
  state: DialogState
  close: () => void
  onCreated: () => void
  save: (link: LinkResponse, patch?: LinkPatch) => void
  busy: boolean
  error?: string
}

export function LinkDialog({ state, close, onCreated, save, busy, error }: Props) {
  const dialog = useRef<HTMLDialogElement>(null)
  const link = state.kind === 'create' ? null : state.link
  const [expiry, setExpiry] = useState(localDateTime(link?.expiresAt ?? null))
  const [errors, setErrors] = useState<ReturnType<typeof validateLink>>({})
  const deleting = state.kind === 'delete'

  useLayoutEffect(() => {
    const element = dialog.current!
    element.showModal()
    return () => element.close()
  }, [])

  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (!link || busy) return
    if (deleting) return save(link)
    const data = new FormData(event.currentTarget)
    const originalUrl = String(data.get('originalUrl')).trim()
    const title = String(data.get('title')).trim()
    const issues = validateLink({ originalUrl, title,
      expiresAt: expiry !== localDateTime(link.expiresAt) ? expiry : undefined })
    setErrors(issues)
    if (Object.keys(issues).length) return
    const patch = buildPatch(link, originalUrl, title, expiry)
    if (!Object.keys(patch).length) return close()
    save(link, patch)
  }

  return (
    <dialog ref={dialog} aria-labelledby="dialog-title" onCancel={event => {
      event.preventDefault()
      if (!busy) close()
    }} className={`link-dialog ${link ? 'max-w-lg' : 'max-w-3xl'}`}>
      <div className="mb-5 flex items-center justify-between">
        <h2 id="dialog-title" className="text-xl font-semibold tracking-tight">
          {deleting ? 'Delete link?' : link ? 'Edit link' : 'Create a link'}
        </h2>
        <button aria-label="Close" className="icon-btn" disabled={busy} onClick={close}><X size={20} /></button>
      </div>
      {!link ? <ShortenForm onCreated={onCreated} /> :
        <form onSubmit={submit}>
          <p className="mb-5 break-all text-sm font-medium text-accent">{link.shortUrl}</p>
          {deleting ? <p className="text-sm leading-relaxed text-muted">
            This short link will stop working and disappear from your dashboard. Its code will stay reserved.
          </p> : (
            <fieldset className="grid min-w-0 gap-4" disabled={busy}>
              <Field name="title" label="Title" defaultValue={link.title ?? ''} error={errors.title} />
              <Field name="originalUrl" label="Destination URL" defaultValue={link.originalUrl} error={errors.originalUrl} />
              <Field name="expiresAt" type="datetime-local" label="Expiration (local time)" value={expiry}
                onChange={event => setExpiry(event.target.value)} error={errors.expiresAt} />
              {expiry && <button type="button" className="justify-self-start text-sm font-medium text-accent"
                onClick={() => setExpiry('')}>Clear expiration</button>}
            </fieldset>
          )}
          {error && <p role="alert" className="error mt-4">{error}</p>}
          <div className="mt-7 flex justify-end gap-3">
            <button type="button" className="control" disabled={busy} onClick={close}>Cancel</button>
            <button disabled={busy} className={deleting ? 'delete-btn' : 'primary'}>
              {deleting && <Trash2 size={16} />}{busy ? 'Working…' : deleting ? 'Delete link' : 'Save changes'}
            </button>
          </div>
        </form>}
    </dialog>
  )
}
