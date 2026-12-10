import type { TransactionStatus } from '@/shared/api/types'
import { transactionStatusLabels } from '@/shared/format/labels'
import { Badge } from '@/shared/ui/Badge'

const tones = { Pending: 'neutral', Succeeded: 'success', Failed: 'danger' } as const

export function TransactionStatusBadge({ status }: { status: TransactionStatus }) {
  return <Badge tone={tones[status]} label={transactionStatusLabels[status]} />
}
