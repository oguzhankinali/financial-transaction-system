const money = new Intl.NumberFormat('tr-TR', { style: 'currency', currency: 'TRY' })
const count = new Intl.NumberFormat('tr-TR')
const date = new Intl.DateTimeFormat('tr-TR', { dateStyle: 'short', timeZone: 'UTC' })
const dateTime = new Intl.DateTimeFormat('tr-TR', {
  dateStyle: 'short',
  timeStyle: 'medium',
  timeZone: 'UTC',
})

export const formatMoney = (value: number) => money.format(value)

export const formatCount = (value: number) => count.format(value)

export const formatDate = (value: string) => date.format(new Date(value))

export const formatDateTime = (value: string) => dateTime.format(new Date(value))

export const formatAccountNumber = (value: string) => value.replace(/(.{4})(?=.)/g, '$1 ')
