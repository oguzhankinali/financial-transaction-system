import { parseId } from '@/shared/input/parse'
import { defaultHistoryFilters, type HistoryFilters } from './historyFilters'

const names = Object.keys(defaultHistoryFilters) as (keyof HistoryFilters)[]

// Filters and page live in the address, so "back" from a transaction returns to the same list.
export function readHistorySearch(search: URLSearchParams) {
  const filters = Object.fromEntries(
    names.map((name) => [name, search.get(name) ?? defaultHistoryFilters[name]]),
  ) as unknown as HistoryFilters

  return { filters, page: parseId(search.get('page') ?? undefined) ?? 1 }
}

export function toHistorySearch(filters: HistoryFilters, page: number) {
  const search = new URLSearchParams()
  for (const name of names) {
    if (filters[name] !== defaultHistoryFilters[name]) search.set(name, filters[name])
  }
  if (page > 1) search.set('page', String(page))
  return search
}
