import { Navigate, useParams } from 'react-router'
import type { RequestDetail } from '../types'
import { LoadError, Loading } from '../ui/Feedback'
import { PageHeader } from '../ui/PageHeader'
import { useApi } from '../useApi'
import { RequestForm } from './RequestForm'

export function EditRequestPage() {
  const { id } = useParams()
  const { data, error, reload } = useApi<RequestDetail>(`/api/requests/${id}`)

  if (error) return <LoadError error={error} onRetry={reload} />
  if (!data) return <Loading />
  if (!data.allowedActions.includes('Edit')) return <Navigate to={`/requests/${id}`} replace />

  return (
    <>
      <PageHeader title={`Edit ${data.typeName} #${data.number}`} />
      <RequestForm typeId={data.typeId} fields={data.formSchema.fields} draft={data} />
    </>
  )
}
