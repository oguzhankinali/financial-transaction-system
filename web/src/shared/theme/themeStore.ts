export type Theme = 'light' | 'dark'

const STORAGE_KEY = 'fts.theme'
const listeners = new Set<() => void>()

// Dark unless the user chose light; the operating system setting is deliberately not followed.
let current: Theme = localStorage.getItem(STORAGE_KEY) === 'light' ? 'light' : 'dark'
apply(current)

export const getTheme = () => current

export function subscribeTheme(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export function toggleTheme() {
  current = current === 'dark' ? 'light' : 'dark'
  localStorage.setItem(STORAGE_KEY, current)
  apply(current)
  listeners.forEach((listener) => listener())
}

function apply(theme: Theme) {
  document.documentElement.dataset.theme = theme
}
