import { MoneyOperationForm } from '@/features/transactions'
import { Card } from '@/shared/ui/Card'
import { AccountSummary } from './AccountSummary'

export function MoneyPage() {
  return (
    <Card title="Yeni işlem">
      <MoneyOperationForm
        renderAccountPreview={(accountId) => <AccountSummary key={accountId} accountId={accountId} />}
      />
    </Card>
  )
}
