import { useEffect, useState } from 'react'

type Status = 'checking' | 'connected' | 'unavailable'

const labels = {
  checking: 'Checking API connection…',
  connected: 'API connected',
  unavailable: 'API unavailable. Start the backend and retry.',
}

export default function App() {
  const [status, setStatus] = useState<Status>('checking')

  useEffect(() => {
    if (status !== 'checking') return
    const controller = new AbortController()

    async function checkHealth() {
      try {
        const response = await fetch('/health', {
          signal: AbortSignal.any([controller.signal, AbortSignal.timeout(5000)]),
        })
        const healthy = response.ok && (await response.json()).status === 'Healthy'
        if (!controller.signal.aborted) setStatus(healthy ? 'connected' : 'unavailable')
      } catch {
        if (!controller.signal.aborted) setStatus('unavailable')
      }
    }

    void checkHealth()
    return () => controller.abort()
  }, [status])

  return (
    <main className="grid min-h-dvh place-items-center bg-slate-50 p-6 text-slate-950">
      <section className="w-full max-w-md rounded-3xl border border-slate-200 bg-white p-8 shadow-sm">
        <p className="text-xs font-bold tracking-widest text-indigo-700 uppercase">Local development</p>
        <h1 className="my-4 text-4xl font-bold tracking-tight">Shortify</h1>
        <p role="status" className="flex items-center gap-3 border-t border-slate-100 pt-5 text-slate-700">
          <span className={`size-2.5 shrink-0 rounded-full ${status === 'connected' ? 'bg-emerald-500' : status === 'checking' ? 'bg-slate-400' : 'bg-amber-500'}`} />
          {labels[status]}
        </p>
        {status === 'unavailable' && (
          <button className="mt-4 cursor-pointer rounded-lg bg-indigo-700 px-4 py-2 font-medium text-white hover:bg-indigo-800"
            onClick={() => setStatus('checking')}>
            Retry
          </button>
        )}
      </section>
    </main>
  )
}
