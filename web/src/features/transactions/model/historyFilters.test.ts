import { describe, expect, it } from 'vitest'
import { defaultHistoryFilters, filtersProblem, toHistoryParams } from './historyFilters'

describe('history filters', () => {
  it('sends only sorting and paging when nothing is filtered', () => {
    const params = toHistoryParams(defaultHistoryFilters, 1, 20)

    expect(JSON.parse(JSON.stringify(params))).toEqual({
      sortBy: 'CreatedAt',
      sortDir: 'Desc',
      page: 1,
      pageSize: 20,
    })
  })

  it('includes the end date by asking for the next day and reads Turkish decimals', () => {
    const filters = {
      ...defaultHistoryFilters,
      fromDate: '2026-12-01',
      toDate: '2026-12-31',
      type: 'Transfer' as const,
      minAmount: '10,50',
      maxAmount: '100',
    }

    expect(toHistoryParams(filters, 2, 20)).toMatchObject({
      from: '2026-12-01',
      to: '2027-01-01',
      type: 'Transfer',
      minAmount: 10.5,
      maxAmount: 100,
      page: 2,
    })
  })

  it('rejects an amount with a thousands separator', () => {
    expect(filtersProblem({ ...defaultHistoryFilters, minAmount: '1.000,00' })).not.toBeNull()
  })
})
