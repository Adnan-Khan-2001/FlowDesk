import { useState } from 'react'
import type { Page, RequestType } from '../types'
import { LoadError, Loading } from '../ui/Feedback'
import { SelectField } from '../ui/FormFields'
import { PageHeader } from '../ui/PageHeader'
import { useApi } from '../useApi'
import { RequestForm } from './RequestForm'

export function NewRequestPage() {
  const { data, error, reload } = useApi<Page<RequestType>>('/api/request-types?pageSize=100')
  const [typeId, setTypeId] = useState('')
  const type = data?.items.find((t) => t.id === typeId)

  return (
    <>
      <PageHeader title="New request" />
      {error ? (
        <LoadError error={error} onRetry={reload} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <p>No request types are available yet. Ask an administrator to add one.</p>
      ) : (
        <div className="space-y-6">
          <div className="max-w-xl">
            <SelectField label="What do you need?" required value={typeId} onChange={(e) => setTypeId(e.target.value)}>
              <option value="">Choose a request type…</option>
              {data.items.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                </option>
              ))}
            </SelectField>
          </div>
          {type && <RequestForm key={type.id} typeId={type.id} fields={type.formSchema.fields} />}
        </div>
      )}
    </>
  )
}
