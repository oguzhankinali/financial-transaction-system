import type { StatusReport } from '@/shared/api/types'
import { formatCount } from '@/shared/format/format'
import { transactionTypeLabels } from '@/shared/format/labels'
import { Bar } from './Bar'
import { FailureReasonTable } from './FailureReasonTable'
import { Totals } from './Totals'

export function StatusResult({ report }: { report: StatusReport }) {
  return (
    <>
      <Totals
        items={[
          { label: 'Toplam işlem', value: formatCount(report.totalCount) },
          { label: 'Başarılı', value: formatCount(report.succeededCount) },
          { label: 'Başarısız', value: formatCount(report.failedCount) },
        ]}
      />
      <table>
        <thead>
          <tr>
            <th>Tür</th>
            <th className="numeric">Başarılı</th>
            <th className="numeric">Başarısız</th>
            <th>Başarı oranı</th>
          </tr>
        </thead>
        <tbody>
          {report.byType.map((row) => (
            <tr key={row.type}>
              <td>{transactionTypeLabels[row.type]}</td>
              <td className="numeric">{formatCount(row.succeededCount)}</td>
              <td className="numeric">{formatCount(row.failedCount)}</td>
              <td>
                <Bar value={row.succeededCount} max={row.succeededCount + row.failedCount} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
      {report.failureReasons.length > 0 && <FailureReasonTable reasons={report.failureReasons} />}
    </>
  )
}
