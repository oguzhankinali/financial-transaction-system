import { ApiError } from '@/shared/api/ApiError'
import { errorMessage } from '@/shared/api/errorMessage'
import { fieldLabel } from '@/shared/format/labels'
import { Alert } from './Alert'

export function ErrorAlert({ error }: { error: unknown }) {
  const fieldErrors = error instanceof ApiError ? error.fieldErrors : []

  return (
    <Alert tone="danger">
      <p>{errorMessage(error)}</p>
      {fieldErrors.map(({ field, code, message }) => (
        <p key={`${field}-${code}`}>
          {fieldLabel(field)}: {message}
        </p>
      ))}
    </Alert>
  )
}
