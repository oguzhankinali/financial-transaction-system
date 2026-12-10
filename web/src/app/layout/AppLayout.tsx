import { Outlet } from 'react-router'
import styles from './AppLayout.module.css'
import { Sidebar } from './Sidebar'
import { TopBar } from './TopBar'

export function AppLayout() {
  return (
    <div className={styles.layout}>
      <Sidebar />
      <div className={styles.content}>
        <TopBar />
        <main className={styles.main}>
          <Outlet />
        </main>
      </div>
    </div>
  )
}
