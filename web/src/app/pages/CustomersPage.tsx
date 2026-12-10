import { useState } from 'react'
import { useNavigate } from 'react-router'
import { CustomerForm, CustomerList } from '@/features/customers'
import { paths } from '@/shared/paths'
import { useCanWrite } from '@/shared/session/useSession'
import { Button } from '@/shared/ui/Button'
import { Card } from '@/shared/ui/Card'

export function CustomersPage() {
  const [isCreating, setIsCreating] = useState(false)
  const canWrite = useCanWrite()
  const navigate = useNavigate()

  return (
    <>
      {isCreating && (
        <Card title="Yeni müşteri">
          <CustomerForm
            onSaved={(customer) => void navigate(paths.customer(customer.id))}
            onCancel={() => setIsCreating(false)}
          />
        </Card>
      )}
      <Card
        title="Müşteri listesi"
        actions={canWrite && !isCreating && <Button onClick={() => setIsCreating(true)}>Yeni müşteri</Button>}
      >
        <CustomerList />
      </Card>
    </>
  )
}
