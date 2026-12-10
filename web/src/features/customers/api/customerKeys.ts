export const customerKeys = {
  all: ['customers'] as const,
  list: (page: number) => [...customerKeys.all, 'list', page] as const,
  detail: (id: number) => [...customerKeys.all, 'detail', id] as const,
}
