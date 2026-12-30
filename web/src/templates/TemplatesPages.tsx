import { useState } from 'react'
import { Link, useParams } from 'react-router'
import { messageOf, patch } from '../api'
import { approverRoleLabels } from '../labels'
import { NotFoundPage } from '../pages/NotFoundPage'
import type { Page, RequestType } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage, LoadError, Loading } from '../ui/Feedback'
import { PageHeader } from '../ui/PageHeader'
import { cardStyle, primaryLinkStyle, secondaryLinkStyle } from '../ui/styles'
import { useApi } from '../useApi'
import { TemplateForm } from './TemplateForm'

const allTypes = '/api/request-types?pageSize=100'

export function TemplatesPage() {
  const { data, error, reload } = useApi<Page<RequestType>>(allTypes)
  const [message, setMessage] = useState<string | null>(null)

  async function setActive(type: RequestType, active: boolean) {
    setMessage(null)
    try {
      await patch(`/api/request-types/${type.id}`, { active })
      reload()
    } catch (cause) {
      setMessage(messageOf(cause))
    }
  }

  return (
    <>
      <PageHeader title="Request types">
        <Link to="/templates/new" className={primaryLinkStyle}>
          New request type
        </Link>
      </PageHeader>
      {message && <ErrorMessage>{message}</ErrorMessage>}
      {error ? (
        <LoadError error={error} onRetry={reload} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <p>There are no request types yet.</p>
      ) : (
        <ul className="max-w-3xl space-y-3">
          {data.items.map((type) => (
            <li key={type.id} className={`flex flex-wrap items-center justify-between gap-3 ${cardStyle}`}>
              <div className="min-w-0">
                <h2 className="font-medium break-words">
                  {type.name}
                  {!type.active && <span className="font-normal text-slate-600"> (inactive)</span>}
                </h2>
                <p className="mt-1 text-sm text-slate-700">
                  Version {type.version}. Due in {type.dueHours} hours. Approved by{' '}
                  {type.steps.map((step) => approverRoleLabels[step.approverRole]).join(', then ')}.
                </p>
              </div>
              <div className="flex gap-2">
                <Link to={`/templates/${type.id}`} aria-label={`Edit ${type.name}`} className={secondaryLinkStyle}>
                  Edit
                </Link>
                <Button
                  variant="secondary"
                  aria-label={`${type.active ? 'Deactivate' : 'Activate'} ${type.name}`}
                  onClick={() => setActive(type, !type.active)}
                >
                  {type.active ? 'Deactivate' : 'Activate'}
                </Button>
              </div>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}

export function NewTemplatePage() {
  return (
    <>
      <PageHeader title="New request type" />
      <TemplateForm />
    </>
  )
}

export function EditTemplatePage() {
  const { id } = useParams()
  const { data, error, reload } = useApi<Page<RequestType>>(allTypes)
  if (error) return <LoadError error={error} onRetry={reload} />
  if (!data) return <Loading />
  const type = data.items.find((t) => t.id === id)
  if (!type) return <NotFoundPage />

  return (
    <>
      <PageHeader title={`Edit ${type.name}`} />
      <p className="mb-6 max-w-3xl text-sm text-slate-700">
        Saving publishes version {type.version + 1}. Requests already submitted keep the version they were submitted with.
      </p>
      <TemplateForm type={type} />
    </>
  )
}
