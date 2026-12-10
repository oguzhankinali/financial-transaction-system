import { useState, type FormEvent } from 'react'
import { Button } from '@/shared/ui/Button'
import { ErrorAlert } from '@/shared/ui/ErrorAlert'
import { Field } from '@/shared/ui/Field'
import { useLogin } from '../hooks/useLogin'

export function LoginForm() {
  const [userName, setUserName] = useState('')
  const [password, setPassword] = useState('')
  const login = useLogin()

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    login.mutate({ userName, password })
  }

  return (
    <form className="stack" onSubmit={handleSubmit}>
      <Field label="Kullanıcı adı">
        <input autoComplete="username" required value={userName} onChange={(e) => setUserName(e.target.value)} />
      </Field>
      <Field label="Parola">
        <input
          type="password"
          autoComplete="current-password"
          required
          value={password}
          onChange={(e) => setPassword(e.target.value)}
        />
      </Field>
      {login.isError && <ErrorAlert error={login.error} />}
      <Button type="submit" disabled={login.isPending}>
        Giriş yap
      </Button>
    </form>
  )
}
