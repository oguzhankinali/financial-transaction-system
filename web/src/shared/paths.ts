export const paths = {
  login: '/login',
  customers: '/customers',
  customer: (id: number) => `/customers/${id}`,
  money: '/money',
  moneyFor: (accountId: number) => `/money?accountId=${accountId}`,
  history: '/history',
  accountHistory: (accountId: number) => `/accounts/${accountId}/history`,
  transaction: (id: number) => `/transactions/${id}`,
  reports: '/reports',
}
