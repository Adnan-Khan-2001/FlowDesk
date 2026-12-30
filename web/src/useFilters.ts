import { useSearchParams } from 'react-router'

/** Filters live in the address, so a filtered page can be bookmarked and survives going back. */
export function useFilters(names: string[]) {
  const [params, setParams] = useSearchParams()

  const query = new URLSearchParams()
  for (const name of names) {
    const value = params.get(name)
    if (value) query.set(name, value)
  }

  function setFilter(name: string, value: string) {
    setParams((current) => {
      const next = new URLSearchParams(current)
      if (value) next.set(name, value)
      else next.delete(name)
      if (name !== 'page') next.delete('page')
      return next
    })
  }

  return { query, value: (name: string) => params.get(name) ?? '', setFilter, clear: () => setParams({}) }
}
