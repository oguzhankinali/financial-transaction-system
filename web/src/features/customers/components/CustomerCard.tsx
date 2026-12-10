import { useState } from 'react'
import { formatDateTime } from '@/shared/format/format'
import { useCanWrite } from '@/shared/session/useSession'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'
import { QueryState } from '@/shared/ui/QueryState'
import { useCustomer } from '../hooks/useCustomer'
import { CustomerForm } from './CustomerForm'

export function CustomerCard({ customerId }: { customerId: number }) {
  const [isEditing, setIsEditing] = useState(false)
  const canWrite = useCanWrite()
  const query = useCustomer(customerId)

  return (
    <QueryState query={query}>
      {(customer) => (
        <Card
          title={`${customer.firstName} ${customer.lastName}`}
          actions={
            canWrite &&
            !isEditing && (
              <Button variant="secondary" onClick={() => setIsEditing(true)}>
                Düzenle
              </Button>
            )
          }
        >
          {isEditing ? (
            <CustomerForm
              customer={customer}
              onSaved={() => setIsEditing(false)}
              onCancel={() => setIsEditing(false)}
            />
          ) : (
            <div>
              <p>{customer.email}</p>
              <p className="muted">
                Müşteri no {customer.id} · Son güncelleme {formatDateTime(customer.updatedAt)} (UTC)
              </p>
            </div>
          )}
        </Card>
      )}
    </QueryState>
  )
}
