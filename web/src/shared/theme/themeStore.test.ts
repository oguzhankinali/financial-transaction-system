import { describe, expect, it } from 'vitest'
import { getTheme, toggleTheme } from './themeStore'

describe('theme', () => {
  it('starts dark and remembers the chosen theme', () => {
    expect(getTheme()).toBe('dark')

    toggleTheme()

    expect(document.documentElement.dataset.theme).toBe('light')
    expect(localStorage.getItem('fts.theme')).toBe('light')
  })
})
