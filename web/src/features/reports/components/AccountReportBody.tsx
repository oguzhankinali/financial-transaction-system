import { useState } from 'react'
import { emptyDateRange } from '@/shared/input/dateRange'
import { QueryState } from '@/shared/ui/QueryState'
import { useAccountReport } from '../hooks/useReports'
import { AccountFlowTable } from './AccountFlowTable'
import { RangeForm } from './RangeForm'

export function AccountReportBody({ accountId }: { accountId: number }) {
  const [range, setRange] = useState(emptyDateRange)
  const report = useAccountReport(accountId, range)

  return (
    <>
      <RangeForm initialRange={emptyDateRange} onApply={setRange} />
      <QueryState query={report}>{(data) => <AccountFlowTable report={data} />}</QueryState>
    </>
  )
}
