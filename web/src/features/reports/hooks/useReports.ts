import { useQuery } from '@tanstack/react-query'
import type { ReportPeriod } from '@/shared/api/types'
import { toRangeParams, type DateRange } from '@/shared/input/dateRange'
import { reportKeys } from '../api/reportKeys'
import { getAccountReport, getStatusReport, getSummaryReport } from '../api/reportsApi'

export function useSummaryReport(range: DateRange, period: ReportPeriod) {
  const query = { ...toRangeParams(range), period }
  return useQuery({ queryKey: reportKeys.summary(query), queryFn: () => getSummaryReport(query) })
}

export function useAccountReport(accountId: number, range: DateRange) {
  const query = toRangeParams(range)
  return useQuery({
    queryKey: reportKeys.account(accountId, query),
    queryFn: () => getAccountReport(accountId, query),
  })
}

export function useStatusReport(range: DateRange) {
  const query = toRangeParams(range)
  return useQuery({ queryKey: reportKeys.status(query), queryFn: () => getStatusReport(query) })
}
