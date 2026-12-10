import type { StatusReport } from '@/shared/api/types'
import { formatCount } from '@/shared/format/format'
import { failureCodeLabel } from '@/shared/format/labels'

export function FailureReasonTable({ reasons }: { reasons: StatusReport['failureReasons'] }) {
  return (
    <table>
      <thead>
        <tr>
          <th>Başarısızlık nedeni</th>
          <th className="numeric">Adet</th>
        </tr>
      </thead>
      <tbody>
        {reasons.map((reason) => (
          <tr key={reason.failureCode}>
            <td>{failureCodeLabel(reason.failureCode)}</td>
            <td className="numeric">{formatCount(reason.count)}</td>
          </tr>
        ))}
      </tbody>
    </table>
  )
}
