import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { customerKeys } from '../api/customerKeys'
import { listCustomers } from '../api/customersApi'

const PAGE_SIZE = 20

export function useCustomers(page: number) {
  return useQuery({
    queryKey: customerKeys.list(page),
    queryFn: () => listCustomers(page, PAGE_SIZE),
    placeholderData: keepPreviousData,
  })
}
