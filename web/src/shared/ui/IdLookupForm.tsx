import { useState, type FormEvent } from 'react'
import { parseId } from '@/shared/input/parse'
import { Button } from './Button'
import { Field } from './Field'

interface IdLookupFormProps {
  label: string
  initialId?: number | null
  onSubmit: (id: number) => void
}

export function IdLookupForm({ label, initialId, onSubmit }: IdLookupFormProps) {
  const [text, setText] = useState(initialId ? String(initialId) : '')
  const id = parseId(text)

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    if (id) onSubmit(id)
  }

  return (
    <form className="row" onSubmit={handleSubmit}>
      <Field label={label}>
        <input inputMode="numeric" value={text} onChange={(event) => setText(event.target.value)} />
      </Field>
      <Button type="submit" disabled={!id}>
        Göster
      </Button>
    </form>
  )
}
