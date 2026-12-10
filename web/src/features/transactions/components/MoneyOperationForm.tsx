import { useState, type FormEvent, type ReactNode } from 'react'
import { parseId } from '@/shared/input/parse'
import { Alert } from '@/shared/ui/Alert'
import { Button } from '@/shared/ui/Button'
import { useMoneyOperation } from '../hooks/useMoneyOperation'
import { emptyMoneyForm, toMoneyCommand, type MoneyFormValues } from '../model/moneyForm'
import { MoneyFields } from './MoneyFields'
import { MoneyResult } from './MoneyResult'
import { PendingOperationNotice } from './PendingOperationNotice'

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

  // The amount is cleared so that a second click cannot repeat a finished operation.
  const clearAmount = () => setValues((current) => ({ ...current, amount: '' }))

  function handleChange(changes: Partial<MoneyFormValues>) {
    setValues({ ...values, ...changes })
    setProblem(null)
    operation.reset()
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    const result = toMoneyCommand(values)
    if ('problem' in result) {
      setProblem(result.problem)
      return
    }

    operation.send(result.command, clearAmount)
  }

  // An unresolved request takes the place of the form, so a second one cannot be started over it.
  const { pending } = operation
  if (pending && !operation.isPending) {
    return (
      <div className="stack">
        <PendingOperationNotice
          command={pending.command}
          onRetry={() => operation.send(pending.command, clearAmount)}
          onDiscard={() => {
            clearAmount()
            operation.discard()
          }}
          renderAccountPreview={renderAccountPreview}
        />
        <MoneyResult transaction={undefined} error={operation.error} />
      </div>
    )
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
