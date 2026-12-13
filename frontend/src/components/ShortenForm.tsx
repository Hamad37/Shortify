import { useEffect, useRef, useState, type FormEvent } from 'react'
import { ArrowRight, ChevronDown, Clipboard, Link2, LoaderCircle, SlidersHorizontal } from 'lucide-react'
import { createLink } from '../api/links'
import { useQueryClient } from '@tanstack/react-query'
import { validateLink } from '../utils/validation'
import { Field } from './Field'
import { LinkResult } from './LinkResult'

export function ShortenForm({ onCreated }: { onCreated?: () => void }) {
  const client = useQueryClient()
  const [url, setUrl] = useState('')
  const [advanced, setAdvanced] = useState(false)
  const [errors, setErrors] = useState<ReturnType<typeof validateLink>>({})
  const [message, setMessage] = useState('')
  const [busy, setBusy] = useState(false)
  const [result, setResult] = useState('')
  const feedback = useRef<HTMLDivElement>(null)

  useEffect(() => {
    if (message || result) feedback.current?.scrollIntoView({ block: 'nearest' })
  }, [message, result])

  function resetFeedback() {
    setErrors({})
    setMessage('')
    setResult('')
  }

  async function paste() {
    resetFeedback()
    try {
      setUrl(await navigator.clipboard.readText())
    } catch {
      setMessage('Clipboard access is blocked. Paste directly into the URL field.')
    }
  }

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    resetFeedback()
    const data = new FormData(event.currentTarget)
    const optional = (name: string) => data.get(name)?.toString().trim() || undefined
    const request = {
      originalUrl: url.trim(),
      title: optional('title'),
      customAlias: optional('customAlias'),
      expiresAt: optional('expiresAt'),
    }
    const issues = validateLink(request)
    if (Object.keys(issues).length) {
      setErrors(issues)
      if (issues.customAlias || issues.title || issues.expiresAt) setAdvanced(true)
      return
    }
    if (request.expiresAt) request.expiresAt = new Date(request.expiresAt).toISOString()
    setBusy(true)
    try {
      const link = await createLink(request)
      setResult(link.shortUrl)
      void client.invalidateQueries({ queryKey: ['links'] })
      onCreated?.()
    } catch (error) {
      setMessage(error instanceof Error ? error.message : 'Unable to create a short link.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <form className="panel" onSubmit={submit} onChange={resetFeedback} noValidate>
      <fieldset disabled={busy} className="min-w-0" aria-busy={busy}>
        <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
          <Field name="originalUrl" type="url" label="Destination URL" value={url} error={errors.originalUrl}
            onChange={event => setUrl(event.target.value)} placeholder="Enter a URL"
            autoComplete="url" icon={<Link2 size={21} className="shrink-0 text-muted" />}
            action={!url && <button type="button" onClick={paste} className="flex items-center gap-1.5 rounded-md bg-tint px-2.5 py-1.5 text-xs font-semibold text-accent hover:brightness-95">
              <Clipboard size={14} />Paste
            </button>} />
          <button className="primary sm:mt-[30px]" type="submit">
            {busy ? <><LoaderCircle className="animate-spin" size={19} />Shortening…</> :
              <>Shorten URL<ArrowRight size={19} /></>}
          </button>
        </div>
        <button className="mt-5 flex items-center gap-2 text-sm font-medium text-muted hover:text-accent"
          type="button" aria-expanded={advanced} aria-controls="options" onClick={() => setAdvanced(!advanced)}>
          <SlidersHorizontal size={16} />Advanced options
          <ChevronDown size={16} className={advanced ? 'rotate-180' : ''} />
        </button>
        <div id="options" hidden={!advanced}>
          <div className="reveal mt-5 grid gap-4 border-t border-line pt-5 sm:grid-cols-2">
            <Field label="Custom alias" name="customAlias" placeholder="my-link" error={errors.customAlias} />
            <Field label="Title" name="title" placeholder="Link title" error={errors.title} />
            <Field label="Expiration (local time)" type="datetime-local" name="expiresAt" error={errors.expiresAt} />
          </div>
        </div>
      </fieldset>
      <div ref={feedback} className="scroll-mb-8">
        {message && <p role="alert" className="error mt-4">{message}</p>}
        {result && <LinkResult url={result} />}
      </div>
    </form>
  )
}
