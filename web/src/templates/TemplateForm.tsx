import { useState, type FormEvent, type ReactNode } from 'react'
import { useNavigate } from 'react-router'
import { ApiError, messageOf, post, type FieldErrors } from '../api'
import { approverRoleLabels, fieldTypeLabels } from '../labels'
import type { ApproverRole, FieldType, RequestType } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage } from '../ui/Feedback'
import { CheckboxField, SelectField, TextArea, TextField } from '../ui/FormFields'
import { cardStyle } from '../ui/styles'
import { move, newField, newStep, toEditorFields, toFormFields, type EditorField } from './editorState'

/** Creates a request type, or publishes the next version of an existing one. */
export function TemplateForm({ type }: { type?: RequestType }) {
  const navigate = useNavigate()
  const [name, setName] = useState(type?.name ?? '')
  const [dueHours, setDueHours] = useState(String(type?.dueHours ?? 72))
  const [fields, setFields] = useState(() => (type ? toEditorFields(type) : [newField()]))
  const [steps, setSteps] = useState(() => type?.steps.map((step) => newStep(step.approverRole)) ?? [newStep()])
  const [errors, setErrors] = useState<FieldErrors>({})
  const [message, setMessage] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  const updateField = (id: string, change: Partial<EditorField>) =>
    setFields((current) => current.map((field) => (field.id === id ? { ...field, ...change } : field)))

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setErrors({})
    setMessage(null)
    const body = {
      dueHours: Number(dueHours),
      formSchema: { fields: toFormFields(fields) },
      steps: steps.map((step, index) => ({ sequence: index + 1, approverRole: step.approverRole })),
    }
    try {
      if (type) await post(`/api/request-types/${type.id}/versions`, body)
      else await post('/api/request-types', { name, ...body })
      await navigate('/templates')
    } catch (error) {
      setBusy(false)
      setMessage(messageOf(error))
      if (error instanceof ApiError) setErrors(error.fieldErrors)
    }
  }

  return (
    <form onSubmit={handleSubmit} className="max-w-3xl space-y-6">
      {message && <ErrorMessage>{message}</ErrorMessage>}

      <div className={`grid gap-4 md:grid-cols-2 ${cardStyle}`}>
        {!type && (
          <TextField label="Name" required maxLength={100} value={name} errors={errors.name} onChange={(e) => setName(e.target.value)} />
        )}
        <TextField
          label="Hours until due"
          type="number"
          required
          min={1}
          max={8760}
          value={dueHours}
          errors={errors.dueHours}
          onChange={(e) => setDueHours(e.target.value)}
        />
      </div>

      <section aria-labelledby="fields-heading" className="space-y-3">
        <h2 id="fields-heading" className="text-lg font-medium">
          Form fields
        </h2>
        {errors['formSchema.fields'] && <ErrorMessage>{errors['formSchema.fields'].join(' ')}</ErrorMessage>}
        {fields.map((field, index) => (
          <FieldEditor
            key={field.id}
            field={field}
            index={index}
            errors={errors}
            onChange={(change) => updateField(field.id, change)}
          >
            <RowButtons
              name={`field ${index + 1}`}
              index={index}
              count={fields.length}
              onMove={(by) => setFields(move(fields, index, by))}
              onRemove={() => setFields(fields.filter((f) => f.id !== field.id))}
            />
          </FieldEditor>
        ))}
        <Button variant="secondary" onClick={() => setFields([...fields, newField()])}>
          Add field
        </Button>
      </section>

      <section aria-labelledby="steps-heading" className="space-y-3">
        <h2 id="steps-heading" className="text-lg font-medium">
          Approval steps, in order
        </h2>
        {errors.steps && <ErrorMessage>{errors.steps.join(' ')}</ErrorMessage>}
        {steps.map((step, index) => (
          <div key={step.id} className={`flex flex-wrap items-end justify-between gap-3 ${cardStyle}`}>
            <div className="min-w-48 flex-1">
              <SelectField
                label={`Step ${index + 1} approver`}
                required
                value={step.approverRole}
                onChange={(e) =>
                  setSteps(steps.map((s) => (s.id === step.id ? { ...s, approverRole: e.target.value as ApproverRole } : s)))
                }
              >
                {(Object.keys(approverRoleLabels) as ApproverRole[]).map((role) => (
                  <option key={role} value={role}>
                    {approverRoleLabels[role]}
                  </option>
                ))}
              </SelectField>
            </div>
            <RowButtons
              name={`step ${index + 1}`}
              index={index}
              count={steps.length}
              onMove={(by) => setSteps(move(steps, index, by))}
              onRemove={() => setSteps(steps.filter((s) => s.id !== step.id))}
            />
          </div>
        ))}
        <Button variant="secondary" onClick={() => setSteps([...steps, newStep()])}>
          Add step
        </Button>
      </section>

      <Button type="submit" disabled={busy}>
        {type ? `Publish version ${type.version + 1}` : 'Create request type'}
      </Button>
    </form>
  )
}

interface FieldEditorProps {
  field: EditorField
  index: number
  errors: FieldErrors
  onChange: (change: Partial<EditorField>) => void
  children: ReactNode
}

function FieldEditor({ field, index, errors, onChange, children }: FieldEditorProps) {
  const errorsFor = (name: string) => errors[`formSchema.fields[${index}].${name}`]
  return (
    <fieldset className={`space-y-4 ${cardStyle}`}>
      <legend className="sr-only">Field {index + 1}</legend>
      <div className="grid gap-4 md:grid-cols-2">
        <TextField
          label="Label"
          required
          maxLength={100}
          value={field.label}
          errors={errorsFor('label') ?? errorsFor('key')}
          onChange={(e) => onChange({ label: e.target.value })}
        />
        <SelectField label="Type" required value={field.type} onChange={(e) => onChange({ type: e.target.value as FieldType })}>
          {(Object.keys(fieldTypeLabels) as FieldType[]).map((fieldType) => (
            <option key={fieldType} value={fieldType}>
              {fieldTypeLabels[fieldType]}
            </option>
          ))}
        </SelectField>
        {(field.type === 'text' || field.type === 'textarea') && (
          <TextField
            label="Maximum length"
            type="number"
            min={1}
            max={4000}
            value={field.maxLength}
            errors={errorsFor('maxLength')}
            onChange={(e) => onChange({ maxLength: e.target.value })}
          />
        )}
        {field.type === 'number' && (
          <>
            <TextField
              label="Minimum"
              type="number"
              step="any"
              value={field.min}
              errors={errorsFor('min')}
              onChange={(e) => onChange({ min: e.target.value })}
            />
            <TextField label="Maximum" type="number" step="any" value={field.max} onChange={(e) => onChange({ max: e.target.value })} />
          </>
        )}
        {field.type === 'select' && (
          <TextArea
            label="Options, one per line"
            required
            value={field.options}
            errors={errorsFor('options')}
            onChange={(e) => onChange({ options: e.target.value })}
          />
        )}
      </div>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <CheckboxField label="Required" checked={field.required} onChange={(e) => onChange({ required: e.target.checked })} />
        {children}
      </div>
    </fieldset>
  )
}

interface RowButtonsProps {
  name: string
  index: number
  count: number
  onMove: (by: -1 | 1) => void
  onRemove: () => void
}

function RowButtons({ name, index, count, onMove, onRemove }: RowButtonsProps) {
  return (
    <div className="flex gap-2">
      <Button variant="secondary" aria-label={`Move ${name} up`} disabled={index === 0} onClick={() => onMove(-1)}>
        Up
      </Button>
      <Button variant="secondary" aria-label={`Move ${name} down`} disabled={index === count - 1} onClick={() => onMove(1)}>
        Down
      </Button>
      <Button variant="secondary" aria-label={`Remove ${name}`} disabled={count === 1} onClick={onRemove}>
        Remove
      </Button>
    </div>
  )
}
