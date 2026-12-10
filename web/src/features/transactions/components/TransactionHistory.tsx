import { useSearchParams } from 'react-router'
import { Card } from '@/shared/ui/Card'
import { Pagination } from '@/shared/ui/Pagination'
import { QueryState } from '@/shared/ui/QueryState'
import { useTransactionHistory } from '../hooks/useTransactionHistory'
import type { HistoryFilters } from '../model/historyFilters'
import { readHistorySearch, toHistorySearch } from '../model/historySearchParams'
import { HistoryFiltersForm } from './HistoryFiltersForm'
import { HistoryTable } from './HistoryTable'

export function TransactionHistory({ accountId }: { accountId: number }) {
  const [search, setSearch] = useSearchParams()
  const { filters, page } = readHistorySearch(search)
  const history = useTransactionHistory(accountId, filters, page)

  const show = (next: HistoryFilters, nextPage: number) =>
    setSearch(toHistorySearch(next, nextPage), { replace: true })

  return (
    <Card title="Hesap hareketleri">
      {/* The key refills the form whenever the address changes. */}
      <HistoryFiltersForm key={search.toString()} initialFilters={filters} onApply={(next) => show(next, 1)} />
      <QueryState query={history}>
        {({ items, pageSize, totalCount }) => (
          <>
            <HistoryTable transactions={items} />
            {totalCount === 0 && <p className="muted">Bu filtrelerle işlem bulunamadı.</p>}
            <Pagination
              page={page}
              pageSize={pageSize}
              totalCount={totalCount}
              onPageChange={(nextPage) => show(filters, nextPage)}
            />
          </>
        )}
      </QueryState>
    </Card>
  )
}
