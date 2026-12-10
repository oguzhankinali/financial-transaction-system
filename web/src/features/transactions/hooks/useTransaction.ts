import { useQuery } from '@tanstack/react-query'
import { transactionKeys } from '../api/transactionKeys'
import { getTransaction } from '../api/transactionsApi'

export function useTransaction(id: number) {
  return useQuery({ queryKey: transactionKeys.detail(id), queryFn: () => getTransaction(id) })
}
