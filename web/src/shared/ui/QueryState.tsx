import type { UseQueryResult } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { isTemporary } from '@/shared/api/ApiError'
import { Button } from './Button'
import { ErrorAlert } from './ErrorAlert'

interface QueryStateProps<T> {
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
}

export function QueryState<T>({ query, children }: QueryStateProps<T>) {
  if (query.isPending) {
    return <p className="muted">Yükleniyor…</p>
  }

  if (query.isError) {
    return (
      <div className="stack">
        <ErrorAlert error={query.error} />
        {isTemporary(query.error) && (
          <div>
            <Button variant="secondary" onClick={() => void query.refetch()}>
              Tekrar dene
            </Button>
          </div>
        )}
      </div>
    )
  }

  return children(query.data)
}
