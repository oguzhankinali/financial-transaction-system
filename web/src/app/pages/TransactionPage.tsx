import { Navigate, useNavigate, useParams } from 'react-router'
import { TransactionDetails } from '@/features/transactions'
import { parseId } from '@/shared/input/parse'
import { paths } from '@/shared/paths'
import { Button } from '@/shared/ui/Button'

export function TransactionPage() {
  const transactionId = parseId(useParams().transactionId)
  const navigate = useNavigate()
  if (!transactionId) return <Navigate to={paths.history} replace />

  return (
    <>
      <div>
        <Button variant="secondary" onClick={() => void navigate(-1)}>
          Geri
        </Button>
      </div>
      <TransactionDetails transactionId={transactionId} />
    </>
  )
}
