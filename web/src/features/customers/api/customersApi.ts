import { apiRequest } from '@/shared/api/client'
import type { Customer, CustomerInput, CustomerPage } from '@/shared/api/types'

export const listCustomers = (page: number, pageSize: number) =>
  apiRequest<CustomerPage>('/api/customers', { query: { page, pageSize } })

export const getCustomer = (id: number) => apiRequest<Customer>(`/api/customers/${id}`)

export const createCustomer = (input: CustomerInput) =>
  apiRequest<Customer>('/api/customers', { method: 'POST', body: input })

export const updateCustomer = (id: number, input: CustomerInput) =>
  apiRequest<Customer>(`/api/customers/${id}`, { method: 'PUT', body: input })
