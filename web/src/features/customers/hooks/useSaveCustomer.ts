import { useMutation, useQueryClient } from '@tanstack/react-query'
import type { CustomerInput } from '@/shared/api/types'
import { customerKeys } from '../api/customerKeys'
import { createCustomer, updateCustomer } from '../api/customersApi'

export function useSaveCustomer(customerId?: number) {
  const queryClient = useQueryClient()

  return useMutation({
    mutationFn: (input: CustomerInput) =>
      customerId ? updateCustomer(customerId, input) : createCustomer(input),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: customerKeys.all }),
  })
}
