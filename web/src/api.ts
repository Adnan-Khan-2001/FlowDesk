interface ProblemDetails {
  title?: string
  code?: string
  errors?: Record<string, string[]>
}

export type FieldErrors = Record<string, string[]>

export class ApiError extends Error {
  readonly status: number
  readonly code?: string
  readonly fieldErrors: FieldErrors

  constructor(status: number, problem: ProblemDetails) {
    super(problem.title ?? 'Something went wrong. Please try again.')
    this.name = 'ApiError'
    this.status = status
    this.code = problem.code
    this.fieldErrors = problem.errors ?? {}
  }
}

/** Sent to the window when the server no longer recognises the session. */
export const sessionEndedEvent = 'flowdesk:session-ended'

export function messageOf(error: unknown): string {
  return error instanceof Error ? error.message : 'Something went wrong. Please try again.'
}

async function request<T>(path: string, init: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, init)
  } catch (cause) {
    throw new Error('FlowDesk could not be reached. Check your connection and try again.', { cause })
  }

  if (!response.ok) {
    if (response.status === 401 && !path.startsWith('/api/auth/')) {
      window.dispatchEvent(new Event(sessionEndedEvent))
    }
    const problem: ProblemDetails = await response.json().catch(() => ({}))
    throw new ApiError(response.status, problem)
  }

  return response.status === 204 ? (undefined as T) : response.json()
}

/** Fetches a fresh antiforgery token each time, because a token stops working after sign-in or sign-out. */
async function send<T>(method: string, path: string, body?: unknown): Promise<T> {
  const { token } = await get<{ token: string }>('/api/auth/antiforgery')
  const headers: Record<string, string> = { 'X-XSRF-TOKEN': token }
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  return request<T>(path, { method, headers, body: body === undefined ? undefined : JSON.stringify(body) })
}

export function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  return request<T>(path, { signal })
}

export function post<T>(path: string, body?: unknown): Promise<T> {
  return send<T>('POST', path, body)
}

export function put<T>(path: string, body: unknown): Promise<T> {
  return send<T>('PUT', path, body)
}

export function patch<T>(path: string, body: unknown): Promise<T> {
  return send<T>('PATCH', path, body)
}
