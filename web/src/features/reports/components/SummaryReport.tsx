import { useState } from 'react'
import type { ReportPeriod } from '@/shared/api/types'
import { addDays, type DateRange } from '@/shared/input/dateRange'
import { Card } from '@/shared/ui/Card'
import { Field } from '@/shared/ui/Field'
import { QueryState } from '@/shared/ui/QueryState'
import { useSummaryReport } from '../hooks/useReports'
import { RangeForm } from './RangeForm'
import { SummaryResult } from './SummaryResult'

const DEFAULT_DAYS = 30

function lastDays(): DateRange {
  const today = new Date().toISOString().slice(0, 10)
  return { fromDate: addDays(today, 1 - DEFAULT_DAYS), toDate: today }
}

export function SummaryReport() {
  const [initialRange] = useState(lastDays)
  const [range, setRange] = useState(initialRange)
  const [period, setPeriod] = useState<ReportPeriod>('Day')
  const [draftPeriod, setDraftPeriod] = useState(period)
  const report = useSummaryReport(range, period)

  function apply(nextRange: DateRange) {
    setRange(nextRange)
    setPeriod(draftPeriod)
  }

  return (
    <Card title="Dönem özeti">
      <RangeForm initialRange={initialRange} onApply={apply}>
        <Field label="Dönem">
          <select value={draftPeriod} onChange={(e) => setDraftPeriod(e.target.value as ReportPeriod)}>
            <option value="Day">Günlük</option>
            <option value="Week">Haftalık (pazartesi)</option>
            <option value="Month">Aylık</option>
          </select>
        </Field>
      </RangeForm>
      <QueryState query={report}>{(data) => <SummaryResult report={data} />}</QueryState>
    </Card>
  )
}
