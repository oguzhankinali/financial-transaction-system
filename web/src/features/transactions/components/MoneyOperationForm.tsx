import { useState, type FormEvent, type ReactNode } from 'react'
import { parseId } from '@/shared/input/parse'
import { Alert } from '@/shared/ui/Alert'
import { Button } from '@/shared/ui/Button'
import { useMoneyOperation } from '../hooks/useMoneyOperation'
import { emptyMoneyForm, toMoneyCommand, type MoneyFormValues } from '../model/moneyForm'
import { MoneyFields } from './MoneyFields'
import { MoneyResult } from './MoneyResult'

interface MoneyOperationFormProps {
  initialAccountId: number | null
  renderAccountPreview: (accountId: number) => ReactNode
}

export function MoneyOperationForm({ initialAccountId, renderAccountPreview }: MoneyOperationFormProps) {
  const [values, setValues] = useState(() => ({
    ...emptyMoneyForm,
    accountId: initialAccountId ? String(initialAccountId) : '',
  }))
  const [problem, setProblem] = useState<string | null>(null)
  const operation = useMoneyOperation()

  function handleChange(changes: Partial<MoneyFormValues>) {
    setValues({ ...values, ...changes })
    setProblem(null)
    operation.startNewAttempt()
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const result = toMoneyCommand(values)
    if ('problem' in result) {
      setProblem(result.problem)
      return
    }

    // The amount is cleared so that a second click cannot repeat a completed operation.
    operation.mutate(result.command, {
      onSuccess: () => setValues((current) => ({ ...current, amount: '' })),
    })
  }

  const accountId = parseId(values.accountId)
  const targetAccountId = values.operation === 'transfer' ? parseId(values.targetAccountId) : null

  return (
    <form className="stack" onSubmit={handleSubmit} noValidate>
      <fieldset className="stack" disabled={operation.isPending}>
        <MoneyFields values={values} onChange={handleChange} />
        {accountId && renderAccountPreview(accountId)}
        {targetAccountId && renderAccountPreview(targetAccountId)}
        <div>
          <Button type="submit">{operation.isPending ? 'Gönderiliyor…' : 'İşlemi gönder'}</Button>
        </div>
      </fieldset>
      {problem && <Alert tone="danger">{problem}</Alert>}
      <MoneyResult transaction={operation.data} error={operation.error} />
    </form>
  )
}
