import type { Transaction } from '@/shared/api/types'
import { formatDateTime, formatMoney } from '@/shared/format/format'
import { failureCodeLabel, transactionTypeLabels } from '@/shared/format/labels'
import { Card } from '@/shared/ui/Card'
import { CopyButton } from '@/shared/ui/CopyButton'
import { QueryState } from '@/shared/ui/QueryState'
import { useTransaction } from '../hooks/useTransaction'
import { TransactionStatusBadge } from './TransactionStatusBadge'

function detailRows(transaction: Transaction) {
  const { failureCode, completedAt } = transaction

  return [
    ['Tür', transactionTypeLabels[transaction.type]],
    ['Tutar', formatMoney(transaction.amount)],
    ['Kaynak hesap ID', transaction.sourceAccountId ?? '—'],
    ['Hedef hesap ID', transaction.targetAccountId ?? '—'],
    ['Hata nedeni', failureCode ? failureCodeLabel(failureCode) : '—'],
    ['Oluşturulma (UTC)', formatDateTime(transaction.createdAt)],
    ['Tamamlanma (UTC)', completedAt ? formatDateTime(completedAt) : '—'],
  ]
}

export function TransactionDetails({ transactionId }: { transactionId: number }) {
  const query = useTransaction(transactionId)

  return (
    <QueryState query={query}>
      {(transaction) => (
        <Card title={transaction.referenceNo} actions={<TransactionStatusBadge status={transaction.status} />}>
          <div>
            <CopyButton value={transaction.referenceNo} label="Referans numarasını" />
          </div>
          <table>
            <tbody>
              {detailRows(transaction).map(([label, value]) => (
                <tr key={label}>
                  <th scope="row">{label}</th>
                  <td>{value}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </Card>
      )}
    </QueryState>
  )
}
