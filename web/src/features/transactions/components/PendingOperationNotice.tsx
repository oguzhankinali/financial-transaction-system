import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatMoney } from '@/shared/format/format'
import { paths } from '@/shared/paths'
import { Alert } from '@/shared/ui/Alert'
import { Button } from '@/shared/ui/Button'
import type { MoneyCommand, Operation } from '../model/moneyForm'

const titles: Record<Operation, string> = {
  deposit: 'Para yatırma',
  withdraw: 'Para çekme',
  transfer: 'Transfer',
}

interface PendingOperationNoticeProps {
  command: MoneyCommand
  onRetry: () => void
  onDiscard: () => void
  renderAccountPreview: (accountId: number) => ReactNode
}

export function PendingOperationNotice(props: PendingOperationNoticeProps) {
  const { command, onRetry, onDiscard, renderAccountPreview } = props

  return (
    <div className="stack">
      <Alert tone="danger">
        <p>Bu işlemin sonucu alınamadı; sunucuda uygulanmış olabilir.</p>
      </Alert>
      <p>
        <strong>
          {titles[command.operation]}: {formatMoney(command.amount)}
        </strong>
      </p>
      {renderAccountPreview(command.accountId)}
      {command.targetAccountId && renderAccountPreview(command.targetAccountId)}
      <p className="muted">
        Aynı işlemi tekrar denemek güvenlidir, ikinci kez uygulanmaz. Kaydı silmeden önce{' '}
        <Link to={paths.accountHistory(command.accountId)}>hesap hareketlerini kontrol edin</Link>.
      </p>
      <div className="row">
        <Button onClick={onRetry}>Aynı işlemi tekrar dene</Button>
        <Button variant="secondary" onClick={onDiscard}>
          Kaydı sil
        </Button>
      </div>
    </div>
  )
}
