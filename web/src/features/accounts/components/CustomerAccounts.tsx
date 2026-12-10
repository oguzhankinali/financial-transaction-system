import { useState } from 'react'
import type { Account } from '@/shared/api/types'
import { useCanWrite } from '@/shared/session/useSession'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { ErrorAlert } from '@/shared/ui/ErrorAlert'
import { Pagination } from '@/shared/ui/Pagination'
import { QueryState } from '@/shared/ui/QueryState'
import { useAccountCommands } from '../hooks/useAccountCommands'
import { useCustomerAccounts } from '../hooks/useCustomerAccounts'
import { AccountTable } from './AccountTable'

export function CustomerAccounts({ customerId }: { customerId: number }) {
  const [page, setPage] = useState(1)
  const canWrite = useCanWrite()
  const accounts = useCustomerAccounts(customerId, page)
  const { open, changeStatus } = useAccountCommands(customerId)
  const error = open.error ?? changeStatus.error

  // Starting one command clears the other, so an old error does not outlive a later success.
  function openAccount() {
    changeStatus.reset()
    open.mutate()
  }

  function toggleStatus({ id, isActive }: Account) {
    open.reset()
    changeStatus.mutate({ id, isActive: !isActive })
  }

  return (
    <Card
      title="Hesaplar"
      actions={
        canWrite && (
          <Button disabled={open.isPending} onClick={openAccount}>
            Hesap aç
          </Button>
        )
      }
    >
      {error && <ErrorAlert error={error} />}
      <QueryState query={accounts}>
        {({ items, pageSize, totalCount }) =>
          totalCount === 0 ? (
            <p className="muted">Bu müşterinin hesabı yok.</p>
          ) : (
            <>
              <AccountTable
                accounts={items}
                canWrite={canWrite}
                isBusy={changeStatus.isPending}
                onToggleStatus={toggleStatus}
              />
              <Pagination page={page} pageSize={pageSize} totalCount={totalCount} onPageChange={setPage} />
            </>
          )
        }
      </QueryState>
    </Card>
  )
}
