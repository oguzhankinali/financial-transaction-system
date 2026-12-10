export const paths = {
  login: '/login',
  customers: '/customers',
  customer: (id: number) => `/customers/${id}`,
  money: '/money',
  history: '/history',
  accountHistory: (accountId: number) => `/accounts/${accountId}/history`,
  transaction: (id: number) => `/transactions/${id}`,
  reports: '/reports',
}
