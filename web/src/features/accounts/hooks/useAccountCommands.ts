import { useMutation, useQueryClient } from '@tanstack/react-query'
import { accountKeys } from '../api/accountKeys'
import { openAccount, setAccountStatus } from '../api/accountsApi'

export function useAccountCommands(customerId: number) {
  const queryClient = useQueryClient()
  const refresh = () => queryClient.invalidateQueries({ queryKey: accountKeys.all })

  const open = useMutation({ mutationFn: () => openAccount(customerId), onSuccess: refresh })
  const changeStatus = useMutation({
    mutationFn: ({ id, isActive }: { id: number; isActive: boolean }) => setAccountStatus(id, isActive),
    onSuccess: refresh,
  })

  return { open, changeStatus }
}
