import { Link } from 'react-router'
import type { Account } from '@/shared/api/types'
import { formatAccountNumber, formatDate, formatMoney } from '@/shared/format/format'
import { paths } from '@/shared/paths'
import { Badge } from '@/shared/ui/Badge'
import { Button } from '@/shared/ui/Button'

interface AccountTableProps {
  accounts: Account[]
  canWrite: boolean
  isBusy: boolean
  onToggleStatus: (account: Account) => void
}

export function AccountTable({ accounts, canWrite, isBusy, onToggleStatus }: AccountTableProps) {
  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th>Hesap ID</th>
            <th>Hesap numarası</th>
            <th>Durum</th>
            <th>Açılış</th>
            <th className="numeric">Bakiye</th>
            <th />
          </tr>
        </thead>
        <tbody>
          {accounts.map((account) => (
            <tr key={account.id}>
              <td>{account.id}</td>
              <td>{formatAccountNumber(account.accountNumber)}</td>
              <td>
                <Badge
                  tone={account.isActive ? 'success' : 'neutral'}
                  label={account.isActive ? 'Aktif' : 'Pasif'}
                />
              </td>
              <td>{formatDate(account.createdAt)}</td>
              <td className="numeric">{formatMoney(account.balance)}</td>
              <td className="numeric">
                <Link to={paths.accountHistory(account.id)}>Hareketler</Link>{' '}
                {canWrite && (
                  <Button variant="secondary" disabled={isBusy} onClick={() => onToggleStatus(account)}>
                    {account.isActive ? 'Pasifleştir' : 'Aktifleştir'}
                  </Button>
                )}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
