import { describe, expect, it } from 'vitest'
import { defaultHistoryFilters } from './historyFilters'
import { readHistorySearch, toHistorySearch } from './historySearchParams'

describe('history address', () => {
  it('stays empty for the default view', () => {
    expect(toHistorySearch(defaultHistoryFilters, 1).toString()).toBe('')
  })

  it('restores the same filters and page', () => {
    const filters = { ...defaultHistoryFilters, type: 'Transfer' as const, minAmount: '10,50' }

    expect(readHistorySearch(toHistorySearch(filters, 3))).toEqual({ filters, page: 3 })
  })
})
