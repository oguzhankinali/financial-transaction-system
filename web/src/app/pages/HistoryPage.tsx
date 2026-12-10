import { useNavigate, useParams } from 'react-router'
import { TransactionHistory } from '@/features/transactions'
import { parseId } from '@/shared/input/parse'
import { paths } from '@/shared/paths'
import { Card } from '@/shared/ui/Card'
import { IdLookupForm } from '@/shared/ui/IdLookupForm'
import { AccountSummary } from './AccountSummary'

export function HistoryPage() {
  const accountId = parseId(useParams().accountId)
  const navigate = useNavigate()

  return (
    <div key={accountId ?? 'none'} className="stack">
      <Card>
        <IdLookupForm
          label="Hesap ID"
          initialId={accountId}
          onSubmit={(id) => void navigate(paths.accountHistory(id))}
        />
        {accountId && <AccountSummary accountId={accountId} />}
        {!accountId && (
          <p className="muted">Hareketlerini görmek için hesap ID girin. ID'ler müşteri sayfasındaki hesap listesindedir.</p>
        )}
      </Card>
      {accountId && <TransactionHistory accountId={accountId} />}
    </div>
  )
}
