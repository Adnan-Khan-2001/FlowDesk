import type { ApproverRole, FieldType, FormField, RequestType } from '../types'

/** One field as the editor holds it: numbers and options stay text while someone is typing. */
export interface EditorField {
  id: string
  /** Fixed once published, because saved answers are stored under it. Null means it follows the label. */
  key: string | null
  label: string
  type: FieldType
  required: boolean
  maxLength: string
  min: string
  max: string
  options: string
}

export interface EditorStep {
  id: string
  approverRole: ApproverRole
}

export const newField = (): EditorField => ({
  id: crypto.randomUUID(),
  key: null,
  label: '',
  type: 'text',
  required: false,
  maxLength: '',
  min: '',
  max: '',
  options: '',
})

export const newStep = (approverRole: ApproverRole = 'Manager'): EditorStep => ({ id: crypto.randomUUID(), approverRole })

export function toEditorFields(type: RequestType): EditorField[] {
  return type.formSchema.fields.map((field) => ({
    id: crypto.randomUUID(),
    key: field.key,
    label: field.label,
    type: field.type,
    required: field.required ?? false,
    maxLength: String(field.maxLength ?? ''),
    min: String(field.min ?? ''),
    max: String(field.max ?? ''),
    options: field.options?.join('\n') ?? '',
  }))
}

/** Turns "Needed by" into "neededBy". */
function keyFor(label: string, taken: Set<string>): string {
  const words = label.normalize('NFKD').replace(/[^A-Za-z0-9 ]/g, '').trim().split(/\s+/)
  const joined = words.map((word, i) => (i === 0 ? word.toLowerCase() : word[0].toUpperCase() + word.slice(1).toLowerCase())).join('')
  const base = (/^[A-Za-z]/.test(joined) ? joined : `field${joined}`).slice(0, 40)
  let key = base
  for (let n = 2; taken.has(key.toLowerCase()); n++) key = `${base}${n}`
  return key
}

export function toFormFields(fields: EditorField[]): FormField[] {
  const taken = new Set(fields.flatMap((field) => (field.key ? [field.key.toLowerCase()] : [])))
  return fields.map((field) => {
    const key = field.key ?? keyFor(field.label, taken)
    taken.add(key.toLowerCase())
    const result: FormField = { key, label: field.label.trim(), type: field.type, required: field.required }
    if ((field.type === 'text' || field.type === 'textarea') && field.maxLength) result.maxLength = Number(field.maxLength)
    if (field.type === 'number' && field.min) result.min = Number(field.min)
    if (field.type === 'number' && field.max) result.max = Number(field.max)
    if (field.type === 'select') {
      result.options = field.options
        .split('\n')
        .map((option) => option.trim())
        .filter(Boolean)
    }
    return result
  })
}

export function move<T>(items: T[], index: number, by: -1 | 1): T[] {
  const next = [...items]
  ;[next[index], next[index + by]] = [next[index + by], next[index]]
  return next
}
