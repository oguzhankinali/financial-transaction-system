import { Link, Navigate, useParams } from 'react-router'
import { CustomerAccounts } from '@/features/accounts'
import { CustomerCard } from '@/features/customers'
import { parseId } from '@/shared/input/parse'
import { paths } from '@/shared/paths'

export function CustomerDetailPage() {
  const customerId = parseId(useParams().customerId)
  if (!customerId) return <Navigate to={paths.customers} replace />

  return (
    <div key={customerId} className="stack">
      <div>
        <Link to={paths.customers}>← Müşteriler</Link>
      </div>
      <CustomerCard customerId={customerId} />
      <CustomerAccounts customerId={customerId} />
    </div>
  )
}
