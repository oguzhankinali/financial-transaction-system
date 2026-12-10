import { Link } from 'react-router'
import type { Account } from '@/shared/api/types'
import { formatAccountNumber, formatDate, formatMoney } from '@/shared/format/format'
import { paths } from '@/shared/paths'
import { Badge } from '@/shared/ui/Badge'
import { Button } from '@/shared/ui/Button'
import { CopyButton } from '@/shared/ui/CopyButton'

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
            <th className="numeric">İşlemler</th>
          </tr>
        </thead>
        <tbody>
          {accounts.map((account) => (
            <tr key={account.id}>
              <td>{account.id}</td>
              <td>
                {formatAccountNumber(account.accountNumber)}{' '}
                <CopyButton value={account.accountNumber} label="Hesap numarasını" />
              </td>
              <td>
                <Badge
                  tone={account.isActive ? 'success' : 'neutral'}
                  label={account.isActive ? 'Aktif' : 'Pasif'}
                />
              </td>
              <td>{formatDate(account.createdAt)}</td>
              <td className="numeric">{formatMoney(account.balance)}</td>
              <td className="numeric">
                <span className="inline-actions">
                  <Link to={paths.accountHistory(account.id)}>Hareketler</Link>
                  {canWrite && account.isActive && <Link to={paths.moneyFor(account.id)}>İşlem yap</Link>}
                  {canWrite && (
                    <Button variant="secondary" disabled={isBusy} onClick={() => onToggleStatus(account)}>
                      {account.isActive ? 'Pasifleştir' : 'Aktifleştir'}
                    </Button>
                  )}
                </span>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
