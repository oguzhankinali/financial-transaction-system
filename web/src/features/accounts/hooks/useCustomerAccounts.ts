import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { accountKeys } from '../api/accountKeys'
import { listCustomerAccounts } from '../api/accountsApi'

const PAGE_SIZE = 10

export function useCustomerAccounts(customerId: number, page: number) {
  return useQuery({
    queryKey: accountKeys.byCustomer(customerId, page),
    queryFn: () => listCustomerAccounts(customerId, page, PAGE_SIZE),
    placeholderData: keepPreviousData,
  })
}
