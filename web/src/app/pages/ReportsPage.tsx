import { useState } from 'react'
import { AccountReport, StatusReport, SummaryReport } from '@/features/reports'
import { Button } from '@/shared/ui/Button'

const reports = [
  { id: 'summary', label: 'Dönem özeti', Component: SummaryReport },
  { id: 'account', label: 'Hesap raporu', Component: AccountReport },
  { id: 'status', label: 'İşlem durumları', Component: StatusReport },
]

export function ReportsPage() {
  const [selected, setSelected] = useState(reports[0])

  return (
    <>
      <div className="row">
        {reports.map((report) => (
          <Button
            key={report.id}
            variant={report.id === selected.id ? 'primary' : 'secondary'}
            aria-pressed={report.id === selected.id}
            onClick={() => setSelected(report)}
          >
            {report.label}
          </Button>
        ))}
      </div>
      <selected.Component />
    </>
  )
}
