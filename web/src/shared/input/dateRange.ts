export interface DateRange {
  fromDate: string
  toDate: string
}

export const emptyDateRange: DateRange = { fromDate: '', toDate: '' }

// The screen includes both days; the API treats "to" as exclusive and dates without offset as UTC.
export function toRangeParams({ fromDate, toDate }: DateRange) {
  return {
    from: fromDate || undefined,
    to: toDate ? addDays(toDate, 1) : undefined,
  }
}

export function addDays(isoDate: string, days: number) {
  const date = new Date(`${isoDate}T00:00:00Z`)
  // A year of more than four digits cannot be parsed; the value is sent as is and the API answers 400.
  if (Number.isNaN(date.getTime())) return isoDate

  date.setUTCDate(date.getUTCDate() + days)
  return date.toISOString().slice(0, 10)
}
