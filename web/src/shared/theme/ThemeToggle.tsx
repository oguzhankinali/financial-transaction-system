import { useSyncExternalStore } from 'react'
import { Button } from '@/shared/ui/Button'
import { getTheme, subscribeTheme, toggleTheme } from './themeStore'

export function ThemeToggle() {
  const theme = useSyncExternalStore(subscribeTheme, getTheme)

  return (
    <Button variant="secondary" onClick={toggleTheme}>
      {theme === 'dark' ? 'Açık tema' : 'Koyu tema'}
    </Button>
  )
}
