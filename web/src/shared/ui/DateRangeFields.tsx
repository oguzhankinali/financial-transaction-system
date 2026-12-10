import type { DateRange } from '@/shared/input/dateRange'
import { Field } from './Field'

interface DateRangeFieldsProps {
  value: DateRange
  onChange: (range: DateRange) => void
}

export function DateRangeFields({ value, onChange }: DateRangeFieldsProps) {
  return (
    <>
      <Field label="Başlangıç (UTC)">
        <input
          type="date"
          value={value.fromDate}
          onChange={(event) => onChange({ ...value, fromDate: event.target.value })}
        />
      </Field>
      <Field label="Bitiş (dahil)">
        <input
          type="date"
          value={value.toDate}
          onChange={(event) => onChange({ ...value, toDate: event.target.value })}
        />
      </Field>
    </>
  )
}
