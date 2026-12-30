import type { FormField, Payload } from '../types'

/** What the inputs hold. Everything except a checkbox is text until it is sent. */
export type FormValues = Record<string, string | boolean>

export function toFormValues(fields: FormField[], payload: Payload): FormValues {
  return Object.fromEntries(
    fields.map((field) => {
      const answer = payload[field.key]
      return [field.key, field.type === 'checkbox' ? answer === true : String(answer ?? '')]
    }),
  )
}

/** Leaves out blank answers, so an optional field is simply absent. */
export function toPayload(fields: FormField[], values: FormValues): Payload {
  const payload: Payload = {}
  for (const field of fields) {
    const value = values[field.key]
    if (typeof value === 'boolean') payload[field.key] = value
    else if (value?.trim()) payload[field.key] = field.type === 'number' ? Number(value) : value
  }
  return payload
}
