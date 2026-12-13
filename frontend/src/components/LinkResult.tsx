import { useState } from 'react'
import { ArrowUpRight, Check, CircleCheck, Copy } from 'lucide-react'

export function LinkResult({ url }: { url: string }) {
  const [status, setStatus] = useState<'ready' | 'copied' | 'failed'>('ready')

  async function copy() {
    try {
      await navigator.clipboard.writeText(url)
      setStatus('copied')
      setTimeout(() => setStatus('ready'), 2200)
    } catch {
      setStatus('failed')
    }
  }

  return (
    <div className="reveal mt-5 rounded-xl bg-tint p-4" role="status">
      <div className="mb-2 flex items-center gap-2 text-sm font-semibold">
        <CircleCheck size={17} className="text-accent" /> Your short link is ready
      </div>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <a className="break-all font-medium text-accent hover:underline" href={url} target="_blank" rel="noreferrer">
          {url}<ArrowUpRight className="ml-1 inline" size={16} />
        </a>
        <button type="button" onClick={copy} className="flex items-center gap-2 rounded-lg border border-line bg-surface px-3 py-2 text-sm font-medium hover:text-accent">
          {status === 'copied' ? <><Check size={16} />Copied!</> : <><Copy size={16} />Copy link</>}
        </button>
      </div>
      {status === 'failed' && <p className="error mt-2">Clipboard unavailable. Select the link and copy it manually.</p>}
    </div>
  )
}
