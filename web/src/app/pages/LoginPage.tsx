import { Navigate } from 'react-router'
import { LoginForm } from '@/features/auth'
import { paths } from '@/shared/paths'
import { useSession } from '@/shared/session/useSession'
import { ThemeToggle } from '@/shared/theme/ThemeToggle'
import { Card } from '@/shared/ui/Card'
import styles from './LoginPage.module.css'

export function LoginPage() {
  if (useSession()) return <Navigate to={paths.customers} replace />

  return (
    <main className={styles.page}>
      <div className={styles.theme}>
        <ThemeToggle />
      </div>
      <div className={styles.panel}>
        <Card title="Finansal İşlem Sistemi">
          <LoginForm />
        </Card>
      </div>
    </main>
  )
}
