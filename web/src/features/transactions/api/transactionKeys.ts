import type { QueryParams } from '@/shared/api/client'

export const transactionKeys = {
  all: ['transactions'] as const,
  history: (accountId: number, query: QueryParams) =>
    [...transactionKeys.all, 'history', accountId, query] as const,
  detail: (id: number) => [...transactionKeys.all, 'detail', id] as const,
}
