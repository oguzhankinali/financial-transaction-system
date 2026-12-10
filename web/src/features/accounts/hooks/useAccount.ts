import { useQuery } from '@tanstack/react-query'
import { accountKeys } from '../api/accountKeys'
import { getAccount } from '../api/accountsApi'

export function useAccount(id: number) {
  return useQuery({ queryKey: accountKeys.detail(id), queryFn: () => getAccount(id) })
}
