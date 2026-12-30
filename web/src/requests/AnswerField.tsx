import type { FormField } from '../types'
import { CheckboxField, SelectField, TextArea, TextField } from '../ui/FormFields'

interface AnswerFieldProps {
  field: FormField
  value: string | boolean
  errors?: string[]
  onChange: (value: string | boolean) => void
}

/** Renders one question from a template. */
export function AnswerField({ field, value, errors, onChange }: AnswerFieldProps) {
  const common = { label: field.label, required: field.required, errors }
  const text = String(value)

  switch (field.type) {
    case 'checkbox':
      return <CheckboxField {...common} checked={value === true} onChange={(e) => onChange(e.target.checked)} />
    case 'select':
      return (
        <SelectField {...common} value={text} onChange={(e) => onChange(e.target.value)}>
          <option value="">Choose…</option>
          {field.options?.map((option) => (
            <option key={option}>{option}</option>
          ))}
        </SelectField>
      )
    case 'textarea':
      return (
        <TextArea {...common} value={text} maxLength={field.maxLength ?? undefined} onChange={(e) => onChange(e.target.value)} />
      )
    default:
      return (
        <TextField
          {...common}
          type={field.type}
          value={text}
          maxLength={field.maxLength ?? undefined}
          min={field.min ?? undefined}
          max={field.max ?? undefined}
          step={field.type === 'number' ? 'any' : undefined}
          onChange={(e) => onChange(e.target.value)}
        />
      )
  }
}
