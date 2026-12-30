import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router'
import { ApiError, messageOf, post, put, type FieldErrors } from '../api'
import { priorities } from '../labels'
import type { FormField, Priority, RequestDetail } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage } from '../ui/Feedback'
import { SelectField } from '../ui/FormFields'
import { cardStyle } from '../ui/styles'
import { AnswerField } from './AnswerField'
import { toFormValues, toPayload } from './answers'

interface RequestFormProps {
  typeId: string
  fields: FormField[]
  /** The draft being edited, or nothing for a new request. */
  draft?: RequestDetail
}

export function RequestForm({ typeId, fields, draft }: RequestFormProps) {
  const navigate = useNavigate()
  const [saved, setSaved] = useState(draft)
  const [priority, setPriority] = useState<Priority>(draft?.priority ?? 'Normal')
  const [values, setValues] = useState(() => toFormValues(fields, draft?.payload ?? {}))
  const [errors, setErrors] = useState<FieldErrors>({})
  const [message, setMessage] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const button = (event.nativeEvent as SubmitEvent).submitter as HTMLButtonElement | null
    const submitting = button?.value === 'submit'
    setBusy(true)
    setErrors({})
    setMessage(null)
    try {
      const payload = toPayload(fields, values)
      const request = saved
        ? await put<RequestDetail>(`/api/requests/${saved.id}`, { priority, payload, rowVersion: saved.rowVersion })
        : await post<RequestDetail>('/api/requests', { typeId, priority, payload })
      // Remember the draft, so a refused submission does not create a second one on the next try.
      setSaved(request)
      if (submitting) await post(`/api/requests/${request.id}/submit`, { rowVersion: request.rowVersion })
      await navigate(`/requests/${request.id}`)
    } catch (error) {
      setBusy(false)
      setMessage(messageOf(error))
      if (error instanceof ApiError) setErrors(error.fieldErrors)
    }
  }

  return (
    <form onSubmit={handleSubmit} className={`max-w-xl space-y-4 ${cardStyle}`}>
      {message && <ErrorMessage>{message}</ErrorMessage>}
      <SelectField label="Priority" required value={priority} onChange={(e) => setPriority(e.target.value as Priority)}>
        {priorities.map((p) => (
          <option key={p}>{p}</option>
        ))}
      </SelectField>
      {fields.map((field) => (
        <AnswerField
          key={field.key}
          field={field}
          value={values[field.key]}
          errors={errors[`payload.${field.key}`]}
          onChange={(value) => setValues((current) => ({ ...current, [field.key]: value }))}
        />
      ))}
      <div className="flex flex-wrap gap-3 pt-2">
        <Button type="submit" value="submit" disabled={busy}>
          Submit for approval
        </Button>
        {/* A draft may be incomplete, so the browser's required-field check is skipped. */}
        <Button type="submit" value="save" variant="secondary" formNoValidate disabled={busy}>
          Save draft
        </Button>
      </div>
    </form>
  )
}
