import type { ReactNode } from 'react'
import styles from './Alert.module.css'

export function Alert({ tone, children }: { tone: 'success' | 'danger'; children: ReactNode }) {
  return (
    <div className={`${styles.alert} ${styles[tone]}`} role={tone === 'danger' ? 'alert' : 'status'}>
      {children}
    </div>
  )
}
