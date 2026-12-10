import { useState, type FormEvent } from 'react'
import type { TransactionType } from '@/shared/api/types'
import { transactionTypeLabels } from '@/shared/format/labels'
import { Alert } from '@/shared/ui/Alert'
import { Button } from '@/shared/ui/Button'
import { DateRangeFields } from '@/shared/ui/DateRangeFields'
import { Field } from '@/shared/ui/Field'
import { filtersProblem, type HistoryFilters } from '../model/historyFilters'
import { SortField } from './SortField'

interface HistoryFiltersFormProps {
  initialFilters: HistoryFilters
  onApply: (filters: HistoryFilters) => void
}

export function HistoryFiltersForm({ initialFilters, onApply }: HistoryFiltersFormProps) {
  const [draft, setDraft] = useState(initialFilters)
  const [problem, setProblem] = useState<string | null>(null)
  const change = (changes: Partial<HistoryFilters>) => setDraft({ ...draft, ...changes })

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const found = filtersProblem(draft)
    setProblem(found)
    if (!found) onApply(draft)
  }

  return (
    <form className="stack" onSubmit={handleSubmit}>
      <div className="row">
        <DateRangeFields value={draft} onChange={(range) => change(range)} />
        <Field label="İşlem türü">
          <select value={draft.type} onChange={(e) => change({ type: e.target.value as TransactionType | '' })}>
            <option value="">Tümü</option>
            {Object.entries(transactionTypeLabels).map(([value, label]) => (
              <option key={value} value={value}>
                {label}
              </option>
            ))}
          </select>
        </Field>
        <Field label="En az tutar">
          <input inputMode="decimal" value={draft.minAmount} onChange={(e) => change({ minAmount: e.target.value })} />
        </Field>
        <Field label="En çok tutar">
          <input inputMode="decimal" value={draft.maxAmount} onChange={(e) => change({ maxAmount: e.target.value })} />
        </Field>
        <SortField sortBy={draft.sortBy} sortDir={draft.sortDir} onChange={change} />
        <Button type="submit">Filtrele</Button>
      </div>
      {problem && <Alert tone="danger">{problem}</Alert>}
    </form>
  )
}
