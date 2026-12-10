import { describe, expect, it } from 'vitest'
import { toRangeParams } from './dateRange'

describe('date range', () => {
  it('passes an unreadable date through for the API to reject instead of throwing', () => {
    expect(toRangeParams({ fromDate: '', toDate: '20261-01-01' })).toEqual({ to: '20261-01-01' })
  })
})
