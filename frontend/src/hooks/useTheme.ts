import { useState } from 'react'

export function useTheme() {
  const [dark, setDark] = useState(() => {
    const preference = localStorage.getItem('shortify-theme')
    return preference ? preference === 'dark' : matchMedia('(prefers-color-scheme: dark)').matches
  })

  function toggle() {
    localStorage.setItem('shortify-theme', dark ? 'light' : 'dark')
    setDark(!dark)
  }

  return { dark, toggle }
}
