import { useRef, useState } from 'react'
import { Button } from './Button'

const FEEDBACK_MS = 2000

export function CopyButton({ value, label }: { value: string; label: string }) {
  const [feedback, setFeedback] = useState<string | null>(null)
  const timer = useRef<ReturnType<typeof setTimeout>>(undefined)

  async function copy() {
    // The clipboard is available only on localhost or HTTPS, so failing must be visible.
    const result = await navigator.clipboard.writeText(value).then(
      () => 'Kopyalandı',
      () => 'Kopyalanamadı',
    )
    setFeedback(result)
    clearTimeout(timer.current)
    timer.current = setTimeout(() => setFeedback(null), FEEDBACK_MS)
  }

  return (
    <Button variant="quiet" aria-label={`${label} kopyala`} onClick={() => void copy()}>
      <span aria-live="polite">{feedback ?? 'Kopyala'}</span>
    </Button>
  )
}
