import type { TransactionStatus, TransactionType } from '@/shared/api/types'

export const transactionTypeLabels: Record<TransactionType, string> = {
  Deposit: 'Para yatırma',
  Withdraw: 'Para çekme',
  Transfer: 'Transfer',
}

export const transactionStatusLabels: Record<TransactionStatus, string> = {
  Pending: 'Beklemede',
  Succeeded: 'Başarılı',
  Failed: 'Başarısız',
}

const failureCodeLabels: Record<string, string> = {
  InsufficientBalance: 'Yetersiz bakiye',
  AccountInactive: 'Hesap pasif',
  BalanceLimitExceeded: 'Bakiye üst sınırı aşılıyor',
}

export const failureCodeLabel = (code: string) => failureCodeLabels[code] ?? code

const fieldLabels: Record<string, string> = {
  firstName: 'Ad',
  lastName: 'Soyad',
  email: 'E-posta',
  userName: 'Kullanıcı adı',
  password: 'Parola',
  amount: 'Tutar',
  sourceAccountId: 'Kaynak hesap',
  targetAccountId: 'Hedef hesap',
  from: 'Başlangıç tarihi',
  to: 'Bitiş tarihi',
  minAmount: 'En az tutar',
  maxAmount: 'En çok tutar',
}

export const fieldLabel = (field: string) => fieldLabels[field] ?? field

export const roleLabel = (role: string) => (role === 'Operator' ? 'Operatör' : 'İzleyici')
