import { useAccount } from '@/features/accounts'
import { useCustomer } from '@/features/customers'
import { errorMessage } from '@/shared/api/errorMessage'
import { formatAccountNumber, formatMoney } from '@/shared/format/format'

// Joins two features, so it lives in app: it lets the operator check an account ID before using it.
export function AccountSummary({ accountId }: { accountId: number }) {
  const account = useAccount(accountId)
  const customer = useCustomer(account.data?.customerId)

  if (account.isError) {
    return (
      <p className="muted">
        Hesap ID {accountId}: {errorMessage(account.error)}
      </p>
    )
  }

  if (!account.data) return <p className="muted">Hesap ID {accountId} aranıyor…</p>

  const { accountNumber, balance, isActive } = account.data
  const pendingOwner = customer.isError ? 'Müşteri bilgisi alınamadı' : '…'
  const owner = customer.data ? `${customer.data.firstName} ${customer.data.lastName}` : pendingOwner

  return (
    <p>
      Hesap ID {accountId}: <strong>{owner}</strong> · {formatAccountNumber(accountNumber)} · Bakiye{' '}
      {formatMoney(balance)}
      {!isActive && ' · Pasif hesap'}
    </p>
  )
}
