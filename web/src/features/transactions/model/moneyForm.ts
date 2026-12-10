import { parseAmount, parseId } from '@/shared/input/parse'

export type Operation = 'deposit' | 'withdraw' | 'transfer'

export interface MoneyFormValues {
  operation: Operation
  accountId: string
  targetAccountId: string
  amount: string
}

export interface MoneyCommand {
  operation: Operation
  accountId: number
  targetAccountId: number | null
  amount: number
}

export const emptyMoneyForm: MoneyFormValues = {
  operation: 'deposit',
  accountId: '',
  targetAccountId: '',
  amount: '',
}

export function toMoneyCommand(values: MoneyFormValues): { command: MoneyCommand } | { problem: string } {
  const accountId = parseId(values.accountId)
  const targetAccountId = values.operation === 'transfer' ? parseId(values.targetAccountId) : null
  const amount = parseAmount(values.amount)

  if (!accountId || (values.operation === 'transfer' && !targetAccountId)) {
    return { problem: 'Hesap ID pozitif bir tam sayı olmalıdır.' }
  }

  if (amount === null) {
    return { problem: 'Tutarı 1250 veya 1250,50 biçiminde yazın (binlik ayracı kullanmayın).' }
  }

  return { command: { operation: values.operation, accountId, targetAccountId, amount } }
}
