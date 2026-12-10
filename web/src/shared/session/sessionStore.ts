export interface Session {
  userName: string
  role: string
  accessToken: string
  expiresAt: string
}

const STORAGE_KEY = 'fts.session'

const listeners = new Set<() => void>()
let expiryTimer: ReturnType<typeof setTimeout> | undefined
let current = restore()

export function getSession() {
  return current
}

export function subscribeSession(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export function startSession(session: Session) {
  sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session))
  scheduleExpiry(session)
  publish(session)
}

export function endSession() {
  sessionStorage.removeItem(STORAGE_KEY)
  clearTimeout(expiryTimer)
  publish(null)
}

function publish(session: Session | null) {
  current = session
  listeners.forEach((listener) => listener())
}

function restore(): Session | null {
  const stored = sessionStorage.getItem(STORAGE_KEY)
  if (!stored) return null

  const session = JSON.parse(stored) as Session
  if (Date.parse(session.expiresAt) <= Date.now()) return null

  scheduleExpiry(session)
  return session
}

function scheduleExpiry(session: Session) {
  clearTimeout(expiryTimer)
  expiryTimer = setTimeout(endSession, Date.parse(session.expiresAt) - Date.now())
}
