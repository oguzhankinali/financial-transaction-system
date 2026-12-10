import type { AccountReport } from '@/shared/api/types'
import { formatCount, formatMoney } from '@/shared/format/format'
import { Totals } from './Totals'

export function AccountFlowTable({ report }: { report: AccountReport }) {
  const rows = [
    { label: 'Para yatırma', count: report.depositCount, amount: report.depositAmount },
    { label: 'Para çekme', count: report.withdrawCount, amount: report.withdrawAmount },
    { label: 'Gelen transfer', count: report.incomingTransferCount, amount: report.incomingTransferAmount },
    { label: 'Giden transfer', count: report.outgoingTransferCount, amount: report.outgoingTransferAmount },
  ]

  return (
    <>
      <Totals
        items={[
          { label: 'Toplam giriş', value: formatMoney(report.totalIn) },
          { label: 'Toplam çıkış', value: formatMoney(report.totalOut) },
          { label: 'Net değişim', value: formatMoney(report.netChange) },
        ]}
      />
      <table>
        <thead>
          <tr>
            <th>Hareket</th>
            <th className="numeric">Adet</th>
            <th className="numeric">Tutar</th>
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.label}>
              <td>{row.label}</td>
              <td className="numeric">{formatCount(row.count)}</td>
              <td className="numeric">{formatMoney(row.amount)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </>
  )
}
