import { BrowserRouter, Link, Route, Routes } from 'react-router'
import { LayoutDashboard, Moon, Sun } from 'lucide-react'
import { useTheme } from './hooks/useTheme'
import { HomePage } from './pages/HomePage'

function Notice({ dashboard = false }) {
  return (
    <main className="mx-auto max-w-lg px-6 py-32 text-center">
      <h1 className="text-3xl font-bold">{dashboard ? 'Dashboard' : 'Page not found'}</h1>
      <p className="my-5 text-muted">{dashboard ? 'Link management is coming soon.' : 'This page is unavailable.'}</p>
      <Link className="font-semibold text-accent hover:underline" to="/">Back to the shortener</Link>
    </main>
  )
}

export default function App() {
  const { dark, toggle } = useTheme()
  return (
    <BrowserRouter>
      <div className={`shell min-h-dvh ${dark ? 'dark' : ''}`}>
        <header className="border-b border-line bg-surface">
          <nav className="mx-auto flex h-17 max-w-[1184px] items-center justify-between px-5 sm:h-20 sm:px-10">
            <Link to="/" className="flex items-center gap-2.5 text-[22px] font-bold tracking-[-0.055em] sm:text-[25px]">
              <img src="/mark.svg" width="36" height="36" alt="" />Shortify
            </Link>
            <div className="flex items-center gap-4 sm:gap-6">
              <Link to="/dashboard" className="flex items-center gap-2 text-sm font-medium hover:text-accent">
                <LayoutDashboard className="hidden sm:block" size={17} />Dashboard
              </Link>
              <span className="h-5 w-px bg-line" />
              <button className="-mx-2 rounded-full p-2 hover:bg-tint" onClick={toggle}
                aria-label={dark ? 'Switch to light mode' : 'Switch to dark mode'}>
                {dark ? <Sun size={20} /> : <Moon size={20} />}
              </button>
            </div>
          </nav>
        </header>
        <Routes>
          <Route path="/" element={<HomePage />} />
          <Route path="/dashboard" element={<Notice dashboard />} />
          <Route path="*" element={<Notice />} />
        </Routes>
      </div>
    </BrowserRouter>
  )
}
