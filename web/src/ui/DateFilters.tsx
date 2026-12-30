import { TextField } from './FormFields'

interface DateFiltersProps {
  value: (name: string) => string
  setFilter: (name: string, value: string) => void
}

/** The server compares UTC dates, so the labels say so. */
export function DateFilters({ value, setFilter }: DateFiltersProps) {
  const from = value('createdFrom')
  const to = value('createdTo')
  return (
    <>
      <TextField
        label="Created from (UTC)"
        type="date"
        markOptional={false}
        max={to || undefined}
        value={from}
        onChange={(e) => setFilter('createdFrom', e.target.value)}
      />
      <TextField
        label="Created to (UTC)"
        type="date"
        markOptional={false}
        min={from || undefined}
        value={to}
        onChange={(e) => setFilter('createdTo', e.target.value)}
      />
    </>
  )
}
