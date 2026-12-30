import { messageOf } from '../api'
import { Button } from './Button'

export function Loading() {
  return <output className="block py-6 text-slate-600">Loading…</output>
}

export function ErrorMessage({ children }: { children: string }) {
  return (
    <p role="alert" className="rounded-md border border-red-300 bg-red-50 px-3 py-2 text-sm text-red-900">
      {children}
    </p>
  )
}

export function LoadError({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <div className="space-y-3">
      <ErrorMessage>{messageOf(error)}</ErrorMessage>
      <Button variant="secondary" onClick={onRetry}>
        Try again
      </Button>
    </div>
  )
}
