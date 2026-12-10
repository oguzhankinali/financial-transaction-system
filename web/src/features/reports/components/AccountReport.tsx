import { useState } from 'react'
import { Card } from '@/shared/ui/Card'
import { IdLookupForm } from '@/shared/ui/IdLookupForm'
import { AccountReportBody } from './AccountReportBody'

export function AccountReport() {
  const [accountId, setAccountId] = useState<number | null>(null)

  return (
    <Card title="Hesap hareket raporu">
      <IdLookupForm label="Hesap ID" onSubmit={setAccountId} />
      {!accountId && <p className="muted">Hesap ID'ler müşteri sayfasındaki hesap listesindedir.</p>}
      {accountId && <AccountReportBody key={accountId} accountId={accountId} />}
    </Card>
  )
}
