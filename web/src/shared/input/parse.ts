// Accepts "1250", "1250,50" or "1250.50"; thousands separators are rejected as ambiguous.
export function parseAmount(text: string): number | null {
  const normalized = text.trim().replace(',', '.')
  return /^\d+(\.\d{1,2})?$/.test(normalized) ? Number(normalized) : null
}

export function parseId(text: string | undefined): number | null {
  const id = Number(text)
  return Number.isSafeInteger(id) && id > 0 ? id : null
}
