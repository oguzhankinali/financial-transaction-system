import type { SummaryReport } from '@/shared/api/types'
import { formatCount, formatDate, formatMoney } from '@/shared/format/format'
import { Bar } from './Bar'
import { Totals } from './Totals'

type Period = SummaryReport['periods'][number]

const volume = (p: Period) => p.depositAmount + p.withdrawAmount + p.transferAmount

const amountWithCount = (amount: number, count: number) => `${formatMoney(amount)} (${formatCount(count)})`

export function SummaryResult({ report }: { report: SummaryReport }) {
  const maxVolume = Math.max(0, ...report.periods.map(volume))

  return (
    <>
      <Totals
        items={[
          { label: 'Sisteme giren', value: formatMoney(report.totalInflow) },
          { label: 'Sistemden çıkan', value: formatMoney(report.totalOutflow) },
          { label: 'Net', value: formatMoney(report.netFlow) },
        ]}
      />
      <p className="muted">
        Tutar (adet). Yalnız başarılı işlemler toplanır; işlem olmayan dönemler listelenmez.
      </p>
      <div className="table-scroll">
        <table>
          <thead>
            <tr>
              <th>Dönem başı</th>
              <th className="numeric">Yatırma</th>
              <th className="numeric">Çekme</th>
              <th className="numeric">Transfer</th>
              <th>Hacim</th>
            </tr>
          </thead>
          <tbody>
            {report.periods.map((p) => (
              <tr key={p.periodStart}>
                <td>{formatDate(p.periodStart)}</td>
                <td className="numeric">{amountWithCount(p.depositAmount, p.depositCount)}</td>
                <td className="numeric">{amountWithCount(p.withdrawAmount, p.withdrawCount)}</td>
                <td className="numeric">{amountWithCount(p.transferAmount, p.transferCount)}</td>
                <td>
                  <Bar value={volume(p)} max={maxVolume} />
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </>
  )
}
