import styles from './Totals.module.css'

export function Totals({ items }: { items: { label: string; value: string }[] }) {
  return (
    <dl className={styles.totals}>
      {items.map(({ label, value }) => (
        <div key={label} className={styles.item}>
          <dt className="muted">{label}</dt>
          <dd className={styles.value}>{value}</dd>
        </div>
      ))}
    </dl>
  )
}
