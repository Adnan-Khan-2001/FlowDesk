import { useState, type FormEvent } from 'react'
import { Link } from 'react-router'
import { ApiError, messageOf, post, type FieldErrors } from '../api'
import type { Page, RequestAction, RequestDetail, UserRef } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage } from '../ui/Feedback'
import { SelectField, TextArea } from '../ui/FormFields'
import { cardStyle, secondaryLinkStyle } from '../ui/styles'
import { useApi } from '../useApi'

interface RequestActionsProps {
  request: RequestDetail
  onChanged: (request: RequestDetail) => void
  onStale: () => void
}

type Run = (action: RequestAction, extra?: object) => Promise<void>

/** Shows only what the server says this user can do now. */
export function RequestActions({ request, onChanged, onStale }: RequestActionsProps) {
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const [errors, setErrors] = useState<FieldErrors>({})
  const can = (action: RequestAction) => request.allowedActions.includes(action)

  const run: Run = async (action, extra) => {
    setBusy(true)
    setMessage(null)
    setErrors({})
    try {
      const updated = await post<RequestDetail>(`/api/requests/${request.id}/${action.toLowerCase()}`, {
        rowVersion: request.rowVersion,
        ...extra,
      })
      onChanged(updated)
    } catch (error) {
      if (error instanceof ApiError && (error.code === 'stale-request' || error.status === 404)) {
        onStale()
      } else {
        setMessage(messageOf(error))
        if (error instanceof ApiError) setErrors(error.fieldErrors)
      }
    } finally {
      setBusy(false)
    }
  }

  if (request.allowedActions.length === 0 && !message) return null

  // A template can change after a draft is saved, which makes answers invalid that were fine before.
  const answerErrors = Object.entries(errors).filter(([field]) => field.startsWith('payload.'))

  return (
    <section aria-labelledby="actions-heading" className={`space-y-4 ${cardStyle}`}>
      <h2 id="actions-heading" className="font-medium">
        What you can do
      </h2>
      {message && <ErrorMessage>{message}</ErrorMessage>}
      {answerErrors.length > 0 && (
        <ul className="list-disc pl-5 text-sm text-red-800">
          {answerErrors.map(([field, messages]) => (
            <li key={field}>{messages.join(' ')}</li>
          ))}
        </ul>
      )}

      {can('Approve') && <DecisionForm busy={busy} errors={errors.comment} run={run} />}
      {can('Assign') && <AssignForm busy={busy} current={request.assignee} errors={errors.assigneeId} run={run} />}

      <div className="flex flex-wrap gap-3 empty:hidden">
        {can('Submit') && (
          <Button disabled={busy} onClick={() => run('Submit')}>
            Submit for approval
          </Button>
        )}
        {can('Edit') && (
          <Link to={`/requests/${request.id}/edit`} className={secondaryLinkStyle}>
            Edit draft
          </Link>
        )}
        {can('Start') && (
          <Button disabled={busy} onClick={() => run('Start')}>
            Start work
          </Button>
        )}
        {can('Complete') && (
          <Button disabled={busy} onClick={() => run('Complete')}>
            Mark as complete
          </Button>
        )}
        {can('Cancel') && (
          <Button
            variant="secondary"
            disabled={busy}
            onClick={() => {
              if (window.confirm('Cancel this request? This cannot be undone.')) void run('Cancel')
            }}
          >
            Cancel request
          </Button>
        )}
      </div>
    </section>
  )
}

function DecisionForm({ busy, errors, run }: { busy: boolean; errors?: string[]; run: Run }) {
  const [comment, setComment] = useState('')
  return (
    <div className="space-y-3">
      <TextArea
        label="Comment (required if you reject)"
        markOptional={false}
        maxLength={1000}
        value={comment}
        errors={errors}
        onChange={(e) => setComment(e.target.value)}
      />
      <div className="flex flex-wrap gap-3">
        <Button disabled={busy} onClick={() => run('Approve', { comment })}>
          Approve
        </Button>
        <Button variant="danger" disabled={busy} onClick={() => run('Reject', { comment })}>
          Reject
        </Button>
      </div>
    </div>
  )
}

function AssignForm({ busy, current, errors, run }: { busy: boolean; current: UserRef | null; errors?: string[]; run: Run }) {
  const { data, error } = useApi<Page<UserRef>>('/api/agents?pageSize=100')
  const [assigneeId, setAssigneeId] = useState('')

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    void run('Assign', { assigneeId })
  }

  if (error) return <ErrorMessage>{messageOf(error)}</ErrorMessage>
  return (
    <form onSubmit={handleSubmit} className="space-y-3">
      <SelectField
        label={current ? 'Reassign to' : 'Assign to'}
        required
        value={assigneeId}
        errors={errors}
        onChange={(e) => setAssigneeId(e.target.value)}
      >
        <option value="">Choose an agent…</option>
        {data?.items
          .filter((agent) => agent.id !== current?.id)
          .map((agent) => (
            <option key={agent.id} value={agent.id}>
              {agent.displayName}
            </option>
          ))}
      </SelectField>
      <Button type="submit" disabled={busy}>
        {current ? 'Reassign' : 'Assign'}
      </Button>
    </form>
  )
}
