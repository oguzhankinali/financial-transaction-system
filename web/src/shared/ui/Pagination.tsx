import { formatCount } from '@/shared/format/format'
import { Button } from './Button'
import styles from './Pagination.module.css'

interface PaginationProps {
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
}

export function Pagination({ page, pageSize, totalCount, onPageChange }: PaginationProps) {
  const pageCount = Math.max(1, Math.ceil(totalCount / pageSize))

  return (
    <nav className={styles.pagination} aria-label="Sayfalama">
      <span className="muted">
        {formatCount(totalCount)} kayıt · Sayfa {page} / {pageCount}
      </span>
      <Button variant="secondary" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
        Önceki
      </Button>
      <Button variant="secondary" disabled={page >= pageCount} onClick={() => onPageChange(page + 1)}>
        Sonraki
      </Button>
    </nav>
  )
}
