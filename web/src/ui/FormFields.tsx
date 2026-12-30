import { useId, type InputHTMLAttributes, type ReactNode, type SelectHTMLAttributes, type TextareaHTMLAttributes } from 'react'
import { inputStyle, labelStyle } from './styles'

interface FieldProps {
  label: string
  errors?: string[]
  /** Off for filters, and where the label already explains when an answer is needed. */
  markOptional?: boolean
}

interface ControlProps {
  id: string
  'aria-invalid': true | undefined
  'aria-describedby': string | undefined
}

/** Connects a label and its error messages to one control, so screen readers announce them together. */
function Field({
  label,
  errors,
  required,
  markOptional = true,
  children,
}: FieldProps & { required?: boolean; children: (control: ControlProps) => ReactNode }) {
  const id = useId()
  const errorId = `${id}-error`
  const hasErrors = !!errors?.length
  return (
    <div>
      <label htmlFor={id} className={labelStyle}>
        {label}
        {!required && markOptional && <span className="font-normal text-slate-600"> (optional)</span>}
      </label>
      {children({ id, 'aria-invalid': hasErrors || undefined, 'aria-describedby': hasErrors ? errorId : undefined })}
      {hasErrors && (
        <p id={errorId} className="mt-1 text-sm text-red-800">
          {errors.join(' ')}
        </p>
      )}
    </div>
  )
}

export function TextField({ label, errors, markOptional, ...props }: FieldProps & InputHTMLAttributes<HTMLInputElement>) {
  return (
    <Field label={label} errors={errors} required={props.required} markOptional={markOptional}>
      {(control) => <input {...props} {...control} className={inputStyle} />}
    </Field>
  )
}

export function TextArea({ label, errors, markOptional, ...props }: FieldProps & TextareaHTMLAttributes<HTMLTextAreaElement>) {
  return (
    <Field label={label} errors={errors} required={props.required} markOptional={markOptional}>
      {(control) => <textarea rows={3} {...props} {...control} className={inputStyle} />}
    </Field>
  )
}

export function SelectField({ label, errors, markOptional, children, ...props }: FieldProps & SelectHTMLAttributes<HTMLSelectElement>) {
  return (
    <Field label={label} errors={errors} required={props.required} markOptional={markOptional}>
      {(control) => (
        <select {...props} {...control} className={inputStyle}>
          {children}
        </select>
      )}
    </Field>
  )
}

export function CheckboxField({ label, errors, ...props }: Omit<FieldProps, 'markOptional'> & InputHTMLAttributes<HTMLInputElement>) {
  const id = useId()
  const errorId = `${id}-error`
  const hasErrors = !!errors?.length
  return (
    <div>
      <div className="flex items-center gap-2">
        <input
          {...props}
          id={id}
          type="checkbox"
          className="size-4 accent-teal-800"
          aria-invalid={hasErrors || undefined}
          aria-describedby={hasErrors ? errorId : undefined}
        />
        <label htmlFor={id} className={labelStyle}>
          {label}
        </label>
      </div>
      {hasErrors && (
        <p id={errorId} className="mt-1 text-sm text-red-800">
          {errors.join(' ')}
        </p>
      )}
    </div>
  )
}
