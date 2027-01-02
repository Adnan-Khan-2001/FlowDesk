import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { ApiError } from '../api'
import { activityLabels, approverRoleLabels, formatDate, formatDateTime } from '../labels'
import type { Answer, ApprovalStep, FormField, RequestDetail } from '../types'
import { ErrorMessage, LoadError, Loading } from '../ui/Feedback'
import { PageHeader } from '../ui/PageHeader'
import { OverdueChip, StatusChip } from '../ui/StatusChip'
import { cardStyle, linkStyle } from '../ui/styles'
import { useApi } from '../useApi'
import { RequestActions } from './RequestActions'

export function RequestDetailPage() {
  const { id } = useParams()
  const { data, error, reload, setData } = useApi<RequestDetail>(`/api/requests/${id}`)

  const [isStale, setIsStale] = useState(false)

  if (isStale && error instanceof ApiError && error.status === 404) {
    return (
      <>
        <PageHeader title="Request changed" />
        <ErrorMessage>Someone else changed this request, and it no longer needs you.</ErrorMessage>
        <p className="mt-4">
          <Link to="/" className={linkStyle}>
            Go to the home page
          </Link>
        </p>
      </>
    )
  }
  if (error) return <LoadError error={error} onRetry={reload} />
  if (!data) return <Loading />

  function handleChanged(request: RequestDetail) {
    setIsStale(false)
    setData(request)
  }

  function handleStale() {
    setIsStale(true)
    reload()
  }

  return (
    <>
      <PageHeader title={`${data.typeName} #${data.number}`}>
        <div className="flex gap-2">
          <StatusChip status={data.status} />
          {data.isOverdue && <OverdueChip />}
        </div>
      </PageHeader>
      <div className="grid items-start gap-6 lg:grid-cols-[2fr_1fr]">
        <div className="space-y-6">
          {isStale && <ErrorMessage>Someone else changed this request. The latest version is now shown.</ErrorMessage>}
          <RequestActions request={data} onChanged={handleChanged} onStale={handleStale} />
          <Answers request={data} />
          <Approvals steps={data.steps} />
        </div>
        <div className="space-y-6">
          <Summary request={data} />
          <Timeline request={data} />
        </div>
      </div>
    </>
  )
}

function Details({ rows }: { rows: [string, string][] }) {
  return (
    <dl className="mt-3 grid grid-cols-[minmax(6rem,0.8fr)_minmax(0,1.2fr)] gap-x-3 gap-y-2 text-sm">
      {rows.map(([term, value]) => (
        <div key={term} className="contents">
          <dt className="text-slate-600">{term}</dt>
          <dd className="min-w-0 break-words whitespace-pre-wrap">{value}</dd>
        </div>
      ))}
    </dl>
  )
}

function answerText(field: FormField, answer: Answer | undefined): string {
  if (field.type === 'checkbox') return answer === true ? 'Yes' : 'No'
  if (answer === undefined || answer === null || answer === '') return 'Not answered'
  return field.type === 'date' ? formatDate(String(answer)) : String(answer)
}

function Answers({ request }: { request: RequestDetail }) {
  return (
    <section aria-labelledby="answers-heading" className={cardStyle}>
      <h2 id="answers-heading" className="font-semibold">
        Details
      </h2>
      <Details rows={request.formSchema.fields.map((field) => [field.label, answerText(field, request.payload[field.key])])} />
    </section>
  )
}

function Summary({ request }: { request: RequestDetail }) {
  const rows: [string, string][] = [
    ['Requester', request.requester.displayName],
    ['Assigned to', request.assignee?.displayName ?? 'Nobody'],
    ['Priority', request.priority],
    ['Created', formatDateTime(request.createdAt)],
  ]
  if (request.dueAt) rows.push(['Due', formatDateTime(request.dueAt)])
  if (request.completedAt) rows.push(['Completed', formatDateTime(request.completedAt)])
  return (
    <section aria-labelledby="summary-heading" className={cardStyle}>
      <h2 id="summary-heading" className="font-semibold">
        Summary
      </h2>
      <Details rows={rows} />
    </section>
  )
}

function stepState(step: ApprovalStep): string {
  if (step.decision && step.decidedBy && step.decidedAt) {
    return `${step.decision} by ${step.decidedBy.displayName}, ${formatDateTime(step.decidedAt)}`
  }
  return step.isCurrent ? 'Waiting for a decision' : 'Not reached'
}

function Approvals({ steps }: { steps: ApprovalStep[] }) {
  return (
    <section aria-labelledby="approvals-heading" className={cardStyle}>
      <h2 id="approvals-heading" className="font-semibold">
        Approvals
      </h2>
      <ol className="mt-5 space-y-3 text-sm">
        {steps.map((step, index) => (
          <li key={step.sequence} className={`flex items-start gap-3 rounded-xl border p-3 ${step.isCurrent ? 'border-teal-300 bg-teal-50' : 'border-slate-200'}`}>
            <span className={`flex h-7 w-7 shrink-0 items-center justify-center rounded-full text-xs font-semibold ${step.decision === 'Approved' ? 'bg-green-100 text-green-900' : step.decision === 'Rejected' ? 'bg-red-100 text-red-900' : step.isCurrent ? 'bg-teal-800 text-white' : 'bg-slate-100 text-slate-600'}`}>{step.decision === 'Approved' ? '✓' : step.decision === 'Rejected' ? '×' : index + 1}<span className="sr-only">Step {index + 1}</span></span>
            <div className="min-w-0">
              <p className="font-semibold">{approverRoleLabels[step.approverRole]}</p>
              <p className="text-slate-700">{stepState(step)}</p>
              {step.comment && <p className="mt-1 break-words whitespace-pre-wrap">“{step.comment}”</p>}
            </div>
          </li>
        ))}
      </ol>
    </section>
  )
}

function Timeline({ request }: { request: RequestDetail }) {
  return (
    <section aria-labelledby="timeline-heading" className={cardStyle}>
      <h2 id="timeline-heading" className="font-semibold">
        History
      </h2>
      <ol className="mt-3 space-y-3 border-l border-slate-300 pl-4 text-sm">
        {request.timeline.map((entry, index) => (
          <li key={index}>
            <p>
              <span className="font-semibold">{entry.actor.displayName}</span> {activityLabels[entry.action]}
            </p>
            <p className="text-slate-600">
              <time dateTime={entry.at}>{formatDateTime(entry.at)}</time>
            </p>
          </li>
        ))}
      </ol>
    </section>
  )
}
