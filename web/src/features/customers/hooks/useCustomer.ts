import { useQuery } from '@tanstack/react-query'
import { customerKeys } from '../api/customerKeys'
import { getCustomer } from '../api/customersApi'

export function useCustomer(id: number | undefined) {
  return useQuery({
    queryKey: customerKeys.detail(id ?? 0),
    queryFn: () => getCustomer(id!),
    enabled: id !== undefined,
  })
}
