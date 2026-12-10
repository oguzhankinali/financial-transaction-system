import { NavLink } from 'react-router'
import { paths } from '@/shared/paths'
import { useCanWrite } from '@/shared/session/useSession'
import styles from './Sidebar.module.css'

export function Sidebar() {
  const canWrite = useCanWrite()
  const items = [
    { to: paths.customers, label: 'Müşteriler' },
    ...(canWrite ? [{ to: paths.money, label: 'Para İşlemleri' }] : []),
    { to: paths.history, label: 'İşlem Geçmişi' },
    { to: paths.reports, label: 'Raporlar' },
  ]

  return (
    <aside className={styles.sidebar}>
      <p className={styles.brand}>Finansal İşlem Sistemi</p>
      <nav aria-label="Ana menü">
        {items.map(({ to, label }) => (
          <NavLink
            key={to}
            to={to}
            className={({ isActive }) => (isActive ? `${styles.link} ${styles.active}` : styles.link)}
          >
            {label}
          </NavLink>
        ))}
      </nav>
    </aside>
  )
}
