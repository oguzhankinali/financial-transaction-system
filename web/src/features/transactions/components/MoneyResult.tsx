import { Link } from 'react-router'
import { ApiError } from '@/shared/api/ApiError'
import type { Transaction } from '@/shared/api/types'
import { formatMoney } from '@/shared/format/format'
import { paths } from '@/shared/paths'
import { Alert } from '@/shared/ui/Alert'
import { ErrorAlert } from '@/shared/ui/ErrorAlert'
import { canRetrySameRequest } from '../model/idempotencyKey'

interface MoneyResultProps {
  transaction: Transaction | undefined
  error: Error | null
}

export function MoneyResult({ transaction, error }: MoneyResultProps) {
  if (transaction) {
    return (
      <Alert tone="success">
        <p>İşlem tamamlandı: {formatMoney(transaction.amount)}</p>
        <Link to={paths.transaction(transaction.id)}>{transaction.referenceNo}</Link>
      </Alert>
    )
  }

  if (!error) return null

  return (
    <div className="stack">
      <ErrorAlert error={error} />
      {error instanceof ApiError && error.transactionId && (
        <p>
          Başarısız işlem kaydedildi:{' '}
          <Link to={paths.transaction(error.transactionId)}>{error.referenceNo}</Link>
        </p>
      )}
      {canRetrySameRequest(error) && (
        <p className="muted">
          Alanları değiştirmeden tekrar gönderirseniz işlem ikinci kez uygulanmaz. Sayfadan ayrılacaksanız
          önce işlem geçmişini kontrol edin.
        </p>
      )}
    </div>
  )
}
