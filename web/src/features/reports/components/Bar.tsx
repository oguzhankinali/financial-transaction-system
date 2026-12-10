import styles from './Bar.module.css'

export function Bar({ value, max }: { value: number; max: number }) {
  const width = max > 0 ? (value / max) * 100 : 0

  return (
    <div className={styles.track} aria-hidden="true">
      <div className={styles.fill} style={{ width: `${width}%` }} />
    </div>
  )
}
