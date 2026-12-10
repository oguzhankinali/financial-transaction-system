import { Link } from 'react-router'
import type { Transaction } from '@/shared/api/types'
import { formatDateTime, formatMoney } from '@/shared/format/format'
import { transactionTypeLabels } from '@/shared/format/labels'
import { paths } from '@/shared/paths'
import { TransactionStatusBadge } from './TransactionStatusBadge'

export function HistoryTable({ transactions }: { transactions: Transaction[] }) {
  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Tarih (UTC)</th>
            <th>Referans no</th>
            <th>Tür</th>
            <th>Kaynak ID</th>
            <th>Hedef ID</th>
            <th>Durum</th>
            <th className="numeric">Tutar</th>
          </tr>
        </thead>
        <tbody>
          {transactions.map((transaction) => (
            <tr key={transaction.id}>
              <td>{formatDateTime(transaction.createdAt)}</td>
              <td>
                <Link to={paths.transaction(transaction.id)}>{transaction.referenceNo}</Link>
              </td>
              <td>{transactionTypeLabels[transaction.type]}</td>
              <td>{transaction.sourceAccountId ?? '—'}</td>
              <td>{transaction.targetAccountId ?? '—'}</td>
              <td>
                <TransactionStatusBadge status={transaction.status} />
              </td>
              <td className="numeric">{formatMoney(transaction.amount)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
