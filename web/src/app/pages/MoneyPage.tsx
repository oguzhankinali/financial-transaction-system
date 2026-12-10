import { useSearchParams } from 'react-router'
import { MoneyOperationForm } from '@/features/transactions'
import { parseId } from '@/shared/input/parse'
import { Card } from '@/shared/ui/Card'
import { AccountSummary } from './AccountSummary'

export function MoneyPage() {
  const accountId = parseId(useSearchParams()[0].get('accountId') ?? undefined)

  return (
    <Card title="Yeni işlem">
      <MoneyOperationForm
        key={accountId ?? 'none'}
        initialAccountId={accountId}
        renderAccountPreview={(id) => <AccountSummary key={id} accountId={id} />}
      />
    </Card>
  )
}
