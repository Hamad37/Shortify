import { useState } from 'react'
import { BrowserRouter, Link, NavLink, Navigate, Route, Routes, useLocation, useNavigate } from 'react-router'
import { DashboardPage } from './pages/DashboardPage'
import { LinkDetailsPage } from './pages/LinkDetailsPage'
import { useSession } from './hooks/useSession'
import { request } from './api/links'
import { AuthPage } from './pages/AuthPage'
import { LayoutDashboard, LogOut, Moon, Sun } from 'lucide-react'
import { useTheme } from './hooks/useTheme'
import { HomePage } from './pages/HomePage'

function Notice() {
  return (
    <main className="mx-auto max-w-lg px-6 py-32 text-center">
      <h1 className="text-3xl font-bold">Page not found</h1>
      <p className="my-5 text-muted">This page is unavailable.</p>
      <Link className="font-semibold text-accent hover:underline" to="/">Back to the shortener</Link>
    </main>
  )
}

export default function App() {
  return <BrowserRouter><Shell /></BrowserRouter>
}

function Shell() {
  const { dark, toggle } = useTheme()
  const { session, expired, update } = useSession()
  const { pathname, search, state } = useLocation()
  const navigate = useNavigate()
  const [leaving, setLeaving] = useState(false)
  const [error, setError] = useState('')
  const user = session.data
  const from = typeof state?.from === 'string' && state.from.startsWith('/dashboard') ? state.from : '/'
  const login = <Navigate replace to="/login" state={{ from: pathname + search }} />

  async function logout() {
    setLeaving(true)
    setError('')
    try {
      await request('auth/logout', 'POST')
      update(null)
      navigate('/login', { replace: true })
    } catch (reason) {
      setError(reason instanceof Error ? reason.message : 'Sign out failed.')
    } finally {
      setLeaving(false)
    }
  }

  return (
    <div className={`shell min-h-dvh ${dark ? 'dark' : ''}`}>
      <header className="border-b border-line bg-surface">
        <nav className="mx-auto flex h-17 max-w-[1184px] items-center justify-between px-5 sm:h-20 sm:px-10">
          <Link to="/" className="flex items-center gap-2.5 text-[22px] font-bold tracking-[-0.055em] sm:text-[25px]">
            <img src="/mark.svg" width="36" height="36" alt="" />Shortify
          </Link>
          <div className="flex items-center gap-3 sm:gap-6">
            {user ? <>
              <NavLink to="/dashboard" className="flex items-center gap-2 text-sm font-medium hover:text-accent aria-[current=page]:text-accent">
                <LayoutDashboard size={18} /><span className="sr-only sm:not-sr-only">Dashboard</span>
              </NavLink>
              <span className="hidden max-w-52 truncate text-sm text-muted md:block" title={user.email}>{user.email}</span>
              <button onClick={logout} disabled={leaving} className="flex items-center gap-2 text-sm font-medium hover:text-accent"
                aria-label="Sign out" title={user.email}>
                <LogOut size={18} /><span className="hidden sm:inline">Sign out</span>
              </button>
            </> : session.isSuccess && <Link className="text-xs font-medium text-accent hover:underline sm:text-sm"
              to={pathname === '/login' ? '/register' : '/login'} state={state}>
              {pathname === '/login' ? 'Create account' : 'Sign in'}
            </Link>}
            <span className="h-5 w-px bg-line" />
            <button className="-mx-2 rounded-full p-2 hover:bg-tint" onClick={toggle}
              aria-label={dark ? 'Switch to light mode' : 'Switch to dark mode'}>
              {dark ? <Sun size={20} /> : <Moon size={20} />}
            </button>
          </div>
        </nav>
      </header>
      {user && error && <p className="error mt-4 text-center" role="alert">{error}</p>}
      {session.isPending ? <p role="status" className="p-12 text-center text-muted">Checking session…</p> :
        session.isError ? <div className="p-12 text-center" role="alert">
          <p className="error">{session.error.message}</p>
          <button className="mt-3 text-accent" onClick={() => session.refetch()}>Try again</button>
        </div> :
        <Routes key={user?.email ?? 'guest'}>
          <Route path="/" element={expired && !user ? login : <HomePage signedIn={!!user} />} />
          <Route path="/login" element={user ? <Navigate replace to={from} /> :
            <AuthPage key="login" expired={expired} onSuccess={update} />} />
          <Route path="/register" element={user ? <Navigate replace to={from} /> :
            <AuthPage key="register" register expired={expired} onSuccess={update} />} />
          <Route path="/dashboard" element={user ? <DashboardPage /> : login} />
          <Route path="/dashboard/links/:id" element={user ? <LinkDetailsPage /> : login} />
          <Route path="*" element={<Notice />} />
        </Routes>}
    </div>
  )
}
