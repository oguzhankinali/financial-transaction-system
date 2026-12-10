import { useState } from 'react'
import { Link } from 'react-router'
import { formatDate } from '@/shared/format/format'
import { paths } from '@/shared/paths'
import { Pagination } from '@/shared/ui/Pagination'
import { QueryState } from '@/shared/ui/QueryState'
import { useCustomers } from '../hooks/useCustomers'

export function CustomerList() {
  const [page, setPage] = useState(1)
  const customers = useCustomers(page)

  return (
    <QueryState query={customers}>
      {({ items, pageSize, totalCount }) => (
        <>
          <div className="table-scroll">
            <table>
              <thead>
                <tr>
                  <th>No</th>
                  <th>Ad Soyad</th>
                  <th>E-posta</th>
                  <th>Kayıt tarihi</th>
                </tr>
              </thead>
              <tbody>
                {items.map((customer) => (
                  <tr key={customer.id}>
                    <td>{customer.id}</td>
                    <td>
                      <Link to={paths.customer(customer.id)}>
                        {customer.firstName} {customer.lastName}
                      </Link>
                    </td>
                    <td>{customer.email}</td>
                    <td>{formatDate(customer.createdAt)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          {totalCount === 0 && <p className="muted">Henüz müşteri yok.</p>}
          <Pagination page={page} pageSize={pageSize} totalCount={totalCount} onPageChange={setPage} />
        </>
      )}
    </QueryState>
  )
}
