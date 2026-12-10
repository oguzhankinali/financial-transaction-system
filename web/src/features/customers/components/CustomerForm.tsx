import { useState, type FormEvent } from 'react'
import type { Customer, CustomerInput } from '@/shared/api/types'
import { Button } from '@/shared/ui/Button'
import { ErrorAlert } from '@/shared/ui/ErrorAlert'
import { Field } from '@/shared/ui/Field'
import { useSaveCustomer } from '../hooks/useSaveCustomer'

interface CustomerFormProps {
  customer?: Customer
  onSaved: (customer: Customer) => void
  onCancel: () => void
}

export function CustomerForm({ customer, onSaved, onCancel }: CustomerFormProps) {
  const [values, setValues] = useState<CustomerInput>({
    firstName: customer?.firstName ?? '',
    lastName: customer?.lastName ?? '',
    email: customer?.email ?? '',
  })
  const save = useSaveCustomer(customer?.id)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    save.mutate(values, { onSuccess: onSaved })
  }

  const bind = (name: keyof CustomerInput) => ({
    name,
    required: true,
    value: values[name],
    onChange: (e: { target: { value: string } }) => setValues({ ...values, [name]: e.target.value }),
  })

  return (
    <form className="stack" onSubmit={handleSubmit}>
      <div className="row">
        <Field label="Ad">
          <input {...bind('firstName')} />
        </Field>
        <Field label="Soyad">
          <input {...bind('lastName')} />
        </Field>
        <Field label="E-posta">
          <input {...bind('email')} type="email" />
        </Field>
      </div>
      {save.isError && <ErrorAlert error={save.error} />}
      <div className="row">
        <Button type="submit" disabled={save.isPending}>
          Kaydet
        </Button>
        <Button variant="secondary" onClick={onCancel}>
          Vazgeç
        </Button>
      </div>
    </form>
  )
}
