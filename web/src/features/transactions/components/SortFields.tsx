import type { SortDirection, TransactionSortField } from '@/shared/api/types'
import { Field } from '@/shared/ui/Field'

interface SortFieldsProps {
  sortBy: TransactionSortField
  sortDir: SortDirection
  onChange: (changes: { sortBy?: TransactionSortField; sortDir?: SortDirection }) => void
}

export function SortFields({ sortBy, sortDir, onChange }: SortFieldsProps) {
  return (
    <>
      <Field label="Sıralama">
        <select value={sortBy} onChange={(e) => onChange({ sortBy: e.target.value as TransactionSortField })}>
          <option value="CreatedAt">Tarih</option>
          <option value="Amount">Tutar</option>
        </select>
      </Field>
      <Field label="Yön">
        <select value={sortDir} onChange={(e) => onChange({ sortDir: e.target.value as SortDirection })}>
          <option value="Desc">Azalan</option>
          <option value="Asc">Artan</option>
        </select>
      </Field>
    </>
  )
}
