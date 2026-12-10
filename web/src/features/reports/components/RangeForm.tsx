import { useState, type FormEvent, type ReactNode } from 'react'
import type { DateRange } from '@/shared/input/dateRange'
import { Button } from '@/shared/ui/Button'
import { DateRangeFields } from '@/shared/ui/DateRangeFields'

interface RangeFormProps {
  initialRange: DateRange
  onApply: (range: DateRange) => void
  children?: ReactNode
}

export function RangeForm({ initialRange, onApply, children }: RangeFormProps) {
  const [draft, setDraft] = useState(initialRange)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    onApply(draft)
  }

  return (
    <form className="row" onSubmit={handleSubmit}>
      <DateRangeFields value={draft} onChange={setDraft} />
      {children}
      <Button type="submit">Uygula</Button>
    </form>
  )
}
