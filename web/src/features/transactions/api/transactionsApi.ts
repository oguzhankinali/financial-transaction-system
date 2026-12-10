import { apiRequest, type QueryParams } from '@/shared/api/client'
import type { Transaction, TransactionPage } from '@/shared/api/types'
import type { MoneyCommand } from '../model/moneyForm'

export function sendMoneyOperation(command: MoneyCommand, idempotencyKey: string) {
  const { operation, accountId, targetAccountId, amount } = command
  const isTransfer = operation === 'transfer'
  const path = isTransfer ? '/api/transfers' : `/api/accounts/${accountId}/${operation}`
  const body = isTransfer ? { sourceAccountId: accountId, targetAccountId, amount } : { amount }

  return apiRequest<Transaction>(path, { method: 'POST', body, idempotencyKey })
}

export const listAccountTransactions = (accountId: number, query: QueryParams) =>
  apiRequest<TransactionPage>(`/api/accounts/${accountId}/transactions`, { query })

export const getTransaction = (id: number) => apiRequest<Transaction>(`/api/transactions/${id}`)
