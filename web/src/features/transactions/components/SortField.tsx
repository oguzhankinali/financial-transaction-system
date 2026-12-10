import type { SortDirection, TransactionSortField } from '@/shared/api/types'
import { Field } from '@/shared/ui/Field'

interface SortFieldProps {
  sortBy: TransactionSortField
  sortDir: SortDirection
  onChange: (changes: { sortBy: TransactionSortField; sortDir: SortDirection }) => void
}

const options: { sortBy: TransactionSortField; sortDir: SortDirection; label: string }[] = [
  { sortBy: 'CreatedAt', sortDir: 'Desc', label: 'Tarih: yeniden eskiye' },
  { sortBy: 'CreatedAt', sortDir: 'Asc', label: 'Tarih: eskiden yeniye' },
  { sortBy: 'Amount', sortDir: 'Desc', label: 'Tutar: büyükten küçüğe' },
  { sortBy: 'Amount', sortDir: 'Asc', label: 'Tutar: küçükten büyüğe' },
]

export function SortField({ sortBy, sortDir, onChange }: SortFieldProps) {
  function select(value: string) {
    const { sortBy, sortDir } = options[Number(value)]
    onChange({ sortBy, sortDir })
  }

  return (
    <Field label="Sıralama">
      <select
        value={options.findIndex((o) => o.sortBy === sortBy && o.sortDir === sortDir)}
        onChange={(e) => select(e.target.value)}
      >
        {options.map((option, index) => (
          <option key={option.label} value={index}>
            {option.label}
          </option>
        ))}
      </select>
    </Field>
  )
}
