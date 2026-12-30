import { statusLabels } from '../labels'
import type { RequestStatus } from '../types'

const styles: Record<RequestStatus, string> = {
  Draft: 'bg-slate-100 text-slate-800',
  Submitted: 'bg-sky-100 text-sky-900',
  InReview: 'bg-indigo-100 text-indigo-900',
  Approved: 'bg-teal-100 text-teal-900',
  InProgress: 'bg-amber-100 text-amber-950',
  Completed: 'bg-green-100 text-green-900',
  Rejected: 'bg-red-100 text-red-900',
  Cancelled: 'bg-slate-200 text-slate-800',
}

const chip = 'inline-block whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-medium'

export function StatusChip({ status }: { status: RequestStatus }) {
  return <span className={`${chip} ${styles[status]}`}>{statusLabels[status]}</span>
}

export function OverdueChip() {
  return <span className={`${chip} border border-red-700 text-red-800`}>Overdue</span>
}
