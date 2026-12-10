import { Field } from '@/shared/ui/Field'
import type { MoneyFormValues, Operation } from '../model/moneyForm'

interface MoneyFieldsProps {
  values: MoneyFormValues
  onChange: (changes: Partial<MoneyFormValues>) => void
}

export function MoneyFields({ values, onChange }: MoneyFieldsProps) {
  const isTransfer = values.operation === 'transfer'

  return (
    <div className="row">
      <Field label="İşlem">
        <select value={values.operation} onChange={(e) => onChange({ operation: e.target.value as Operation })}>
          <option value="deposit">Para yatırma</option>
          <option value="withdraw">Para çekme</option>
          <option value="transfer">Transfer</option>
        </select>
      </Field>
      <Field label={isTransfer ? 'Kaynak hesap ID' : 'Hesap ID'}>
        <input inputMode="numeric" value={values.accountId} onChange={(e) => onChange({ accountId: e.target.value })} />
      </Field>
      {isTransfer && (
        <Field label="Hedef hesap ID">
          <input
            inputMode="numeric"
            value={values.targetAccountId}
            onChange={(e) => onChange({ targetAccountId: e.target.value })}
          />
        </Field>
      )}
      <Field label="Tutar (TL)">
        <input inputMode="decimal" value={values.amount} onChange={(e) => onChange({ amount: e.target.value })} />
      </Field>
    </div>
  )
}
