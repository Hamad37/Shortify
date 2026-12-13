import { useState } from 'react'

export function useTheme() {
  const [dark, setDark] = useState(() => {
    try {
      const preference = localStorage.getItem('shortify-theme')
      if (preference) return preference === 'dark'
    } catch {
      // Storage can be blocked by browser privacy settings.
    }
    return matchMedia('(prefers-color-scheme: dark)').matches
  })

  function toggle() {
    setDark(!dark)
    try {
      localStorage.setItem('shortify-theme', dark ? 'light' : 'dark')
    } catch {
      // Keep the in-memory theme for this visit.
    }
  }

  return { dark, toggle }
}
