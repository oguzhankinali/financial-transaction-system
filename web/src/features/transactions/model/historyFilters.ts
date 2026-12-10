import type { QueryParams } from '@/shared/api/client'
import type { SortDirection, TransactionSortField, TransactionType } from '@/shared/api/types'
import { emptyDateRange, toRangeParams, type DateRange } from '@/shared/input/dateRange'
import { parseAmount } from '@/shared/input/parse'

export interface HistoryFilters extends DateRange {
  type: TransactionType | ''
  minAmount: string
  maxAmount: string
  sortBy: TransactionSortField
  sortDir: SortDirection
}

export const defaultHistoryFilters: HistoryFilters = {
  ...emptyDateRange,
  type: '',
  minAmount: '',
  maxAmount: '',
  sortBy: 'CreatedAt',
  sortDir: 'Desc',
}

export function filtersProblem({ minAmount, maxAmount }: HistoryFilters) {
  const isInvalid = [minAmount, maxAmount].some((text) => text !== '' && parseAmount(text) === null)
  return isInvalid ? 'Tutar filtrelerini 1250 veya 1250,50 biçiminde yazın.' : null
}

export function toHistoryParams(filters: HistoryFilters, page: number, pageSize: number): QueryParams {
  return {
    ...toRangeParams(filters),
    type: filters.type || undefined,
    minAmount: parseAmount(filters.minAmount) ?? undefined,
    maxAmount: parseAmount(filters.maxAmount) ?? undefined,
    sortBy: filters.sortBy,
    sortDir: filters.sortDir,
    page,
    pageSize,
  }
}
