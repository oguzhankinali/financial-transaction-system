import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { transactionKeys } from '../api/transactionKeys'
import { listAccountTransactions } from '../api/transactionsApi'
import { toHistoryParams, type HistoryFilters } from '../model/historyFilters'

const PAGE_SIZE = 20

export function useTransactionHistory(accountId: number, filters: HistoryFilters, page: number) {
  const params = toHistoryParams(filters, page, PAGE_SIZE)

  return useQuery({
    queryKey: transactionKeys.history(accountId, params),
    queryFn: () => listAccountTransactions(accountId, params),
    placeholderData: keepPreviousData,
  })
}
