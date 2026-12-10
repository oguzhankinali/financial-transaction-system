import { apiRequest } from '@/shared/api/client'
import type { Account, AccountPage } from '@/shared/api/types'

export const listCustomerAccounts = (customerId: number, page: number, pageSize: number) =>
  apiRequest<AccountPage>(`/api/customers/${customerId}/accounts`, { query: { page, pageSize } })

export const getAccount = (id: number) => apiRequest<Account>(`/api/accounts/${id}`)

export const openAccount = (customerId: number) =>
  apiRequest<Account>(`/api/customers/${customerId}/accounts`, { method: 'POST' })

export const setAccountStatus = (id: number, isActive: boolean) =>
  apiRequest<Account>(`/api/accounts/${id}/status`, { method: 'PATCH', body: { isActive } })
