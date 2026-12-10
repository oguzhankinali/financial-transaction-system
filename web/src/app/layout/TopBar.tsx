import { useMatches } from 'react-router'
import { roleLabel } from '@/shared/format/labels'
import { endSession } from '@/shared/session/sessionStore'
import { useSession } from '@/shared/session/useSession'
import { ThemeToggle } from '@/shared/theme/ThemeToggle'
import { Button } from '@/shared/ui/Button'
import styles from './TopBar.module.css'

export function TopBar() {
  const session = useSession()
  const handle = useMatches().at(-1)?.handle as { title?: string } | undefined

  return (
    <header className={styles.topBar}>
      <h1>{handle?.title}</h1>
      <div className={styles.user}>
        <span className="muted">
          {session?.userName} · {session && roleLabel(session.role)}
        </span>
        <ThemeToggle />
        <Button variant="secondary" onClick={endSession}>
          Çıkış
        </Button>
      </div>
    </header>
  )
}
