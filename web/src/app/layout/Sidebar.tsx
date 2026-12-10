import { Link, useLocation } from 'react-router'
import { paths } from '@/shared/paths'
import { useCanWrite } from '@/shared/session/useSession'
import styles from './Sidebar.module.css'

export function Sidebar() {
  const canWrite = useCanWrite()
  const { pathname } = useLocation()
  const items = [
    { to: paths.customers, label: 'Müşteriler', section: ['/customers'] },
    ...(canWrite ? [{ to: paths.money, label: 'Para İşlemleri', section: ['/money'] }] : []),
    // Account history and transaction detail belong to this section although their addresses differ.
    { to: paths.history, label: 'İşlem Geçmişi', section: ['/history', '/accounts', '/transactions'] },
    { to: paths.reports, label: 'Raporlar', section: ['/reports'] },
  ]

  return (
    <aside className={styles.sidebar}>
      <p className={styles.brand}>Finansal İşlem Sistemi</p>
      <nav aria-label="Ana menü">
        {items.map(({ to, label, section }) => {
          const isActive = section.some((prefix) => pathname.startsWith(prefix))
          return (
            <Link
              key={to}
              to={to}
              aria-current={isActive ? 'page' : undefined}
              className={isActive ? `${styles.link} ${styles.active}` : styles.link}
            >
              {label}
            </Link>
          )
        })}
      </nav>
    </aside>
  )
}
