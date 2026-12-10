import { apiRequest, type QueryParams } from '@/shared/api/client'
import type { AccountReport, StatusReport, SummaryReport } from '@/shared/api/types'

export const getSummaryReport = (query: QueryParams) =>
  apiRequest<SummaryReport>('/api/reports/summary', { query })

export const getAccountReport = (accountId: number, query: QueryParams) =>
  apiRequest<AccountReport>(`/api/reports/accounts/${accountId}`, { query })

export const getStatusReport = (query: QueryParams) =>
  apiRequest<StatusReport>('/api/reports/status', { query })
