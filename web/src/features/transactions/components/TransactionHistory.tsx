import { useState } from 'react'
import { Card } from '@/shared/ui/Card'
import { Pagination } from '@/shared/ui/Pagination'
import { QueryState } from '@/shared/ui/QueryState'
import { useTransactionHistory } from '../hooks/useTransactionHistory'
import { defaultHistoryFilters, type HistoryFilters } from '../model/historyFilters'
import { HistoryFiltersForm } from './HistoryFiltersForm'
import { HistoryTable } from './HistoryTable'

export function TransactionHistory({ accountId }: { accountId: number }) {
  const [filters, setFilters] = useState(defaultHistoryFilters)
  const [page, setPage] = useState(1)
  const history = useTransactionHistory(accountId, filters, page)

  function applyFilters(next: HistoryFilters) {
    setFilters(next)
    setPage(1)
  }

  return (
    <Card title="Hesap hareketleri">
      <HistoryFiltersForm onApply={applyFilters} />
      <QueryState query={history}>
        {({ items, pageSize, totalCount }) => (
          <>
            <HistoryTable transactions={items} />
            {totalCount === 0 && <p className="muted">Bu filtrelerle işlem bulunamadı.</p>}
            <Pagination page={page} pageSize={pageSize} totalCount={totalCount} onPageChange={setPage} />
          </>
        )}
      </QueryState>
    </Card>
  )
}
