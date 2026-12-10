import { useState } from 'react'
import { emptyDateRange } from '@/shared/input/dateRange'
import { Card } from '@/shared/ui/Card'
import { QueryState } from '@/shared/ui/QueryState'
import { useStatusReport } from '../hooks/useReports'
import { RangeForm } from './RangeForm'
import { StatusResult } from './StatusResult'

export function StatusReport() {
  const [range, setRange] = useState(emptyDateRange)
  const report = useStatusReport(range)

  return (
    <Card title="İşlem durumları">
      <RangeForm initialRange={emptyDateRange} onApply={setRange} />
      <QueryState query={report}>{(data) => <StatusResult report={data} />}</QueryState>
    </Card>
  )
}
