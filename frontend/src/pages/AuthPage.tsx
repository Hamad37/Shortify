import { useState, type FormEvent } from 'react'
import { Link, useLocation } from 'react-router'
import { ArrowRight, LockKeyhole, Mail } from 'lucide-react'
import { request } from '../api/links'
import { Field } from '../components/Field'
import type { Account } from '../hooks/useSession'

type Props = { register?: boolean; expired: boolean; onSuccess: (account: Account) => void }

export function AuthPage({ register, expired, onSuccess }: Props) {
  const { state } = useLocation()
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const action = register ? 'Create account' : 'Sign in'

  async function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    if (busy) return
    const data = new FormData(event.currentTarget)
    setError('')
    setBusy(true)
    try {
      const account = await request<Account>(register ? 'auth/register' : 'auth/login', 'POST', {
        email: String(data.get('email')).trim(), password: data.get('password'),
      })
      onSuccess(account)
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Please try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <main className="mx-auto max-w-[492px] px-5 pt-10 pb-16 sm:pt-16">
      <div className="text-center">
        <img src="/mark.svg" width="48" height="48" alt="" className="mx-auto" />
        <h1 className="mt-5 text-3xl font-bold tracking-tight sm:text-4xl">
          {register ? 'Create your account' : 'Welcome back'}
        </h1>
        <p className="mt-3 text-muted">{register ? 'Keep your links and click history in one place.' : 'Sign in to shorten and manage your links.'}</p>
      </div>
      <form className="panel" onSubmit={submit} aria-busy={busy}>
        {expired && !register && <p role="status" className="mb-4 rounded-xl bg-tint p-3 text-sm text-accent">Your session expired. Sign in again.</p>}
        <fieldset disabled={busy} className="grid min-w-0 gap-5">
          <Field name="email" type="email" label="Email address" placeholder="you@example.com"
            icon={<Mail size={19} className="text-muted" />} required autoComplete="username" maxLength={256} />
          <div>
            <Field name="password" type="password" label="Password" required maxLength={256}
              minLength={register ? 12 : undefined} autoComplete={register ? 'new-password' : 'current-password'}
              icon={<LockKeyhole size={19} className="text-muted" />} aria-describedby={register ? 'requirements' : undefined} />
            {register && <p id="requirements" className="mt-2 text-sm leading-relaxed text-muted">
              Use at least 12 characters with uppercase and lowercase letters, a number and a symbol.
            </p>}
          </div>
          {error && <p role="alert" className="error">{error}</p>}
          <button className="primary w-full" disabled={busy}>{busy ? 'Please wait…' : action}<ArrowRight size={18} /></button>
        </fieldset>
        <p className="mt-6 text-center text-sm text-muted">
          {register ? 'Already have an account? ' : 'New to Shortify? '}
          <Link className="font-semibold text-accent hover:underline" to={register ? '/login' : '/register'} state={state}>
            {register ? 'Sign in' : 'Create account'}
          </Link>
        </p>
      </form>
    </main>
  )
}
