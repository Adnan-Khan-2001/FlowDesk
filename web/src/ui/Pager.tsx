import { Button } from './Button'

interface PagerProps {
  page: number
  pageSize: number
  totalCount: number
  onChange: (page: number) => void
}

export function Pager({ page, pageSize, totalCount, onChange }: PagerProps) {
  const lastPage = Math.max(1, Math.ceil(totalCount / pageSize))
  if (lastPage === 1 && page === 1) return null
  return (
    <nav aria-label="Pages" className="mt-4 flex items-center gap-3 text-sm">
      <Button variant="secondary" disabled={page <= 1} onClick={() => onChange(page - 1)}>
        Previous
      </Button>
      <span>
        Page {page} of {lastPage}
      </span>
      <Button variant="secondary" disabled={page >= lastPage} onClick={() => onChange(page + 1)}>
        Next
      </Button>
    </nav>
  )
}
