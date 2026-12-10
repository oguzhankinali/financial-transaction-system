export const accountKeys = {
  all: ['accounts'] as const,
  byCustomer: (customerId: number, page: number) =>
    [...accountKeys.all, 'customer', customerId, page] as const,
  detail: (id: number) => [...accountKeys.all, 'detail', id] as const,
}
