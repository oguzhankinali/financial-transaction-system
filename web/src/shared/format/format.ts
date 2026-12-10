const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const count = new Intl.NumberFormat('tr-TR')
const dayParts = { day: '2-digit', month: '2-digit', year: 'numeric', timeZone: 'UTC' } as const
const date = new Intl.DateTimeFormat('tr-TR', dayParts)
const dateTime = new Intl.DateTimeFormat('tr-TR', {
  ...dayParts,
  hour: '2-digit',
  minute: '2-digit',
  second: '2-digit',
})

export const formatMoney = (value: number) => money.format(value)

export const formatCount = (value: number) => count.format(value)

export const formatDate = (value: string) => date.format(new Date(value))

export const formatDateTime = (value: string) => dateTime.format(new Date(value))

export const formatAccountNumber = (value: string) => value.replace(/(.{4})(?=.)/g, '$1 ')
