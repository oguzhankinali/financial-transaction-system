import styles from './Badge.module.css'

export function Badge({ tone, label }: { tone: 'success' | 'danger' | 'neutral'; label: string }) {
  return <span className={`${styles.badge} ${styles[tone]}`}>{label}</span>
}
