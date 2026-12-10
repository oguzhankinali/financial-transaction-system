import type { QueryParams } from '@/shared/api/client'

export const reportKeys = {
  all: ['reports'] as const,
  summary: (query: QueryParams) => [...reportKeys.all, 'summary', query] as const,
  account: (accountId: number, query: QueryParams) =>
    [...reportKeys.all, 'account', accountId, query] as const,
  status: (query: QueryParams) => [...reportKeys.all, 'status', query] as const,
}
