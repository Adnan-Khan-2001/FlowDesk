interface ProblemDetails {
  title?: string
  errors?: Record<string, string[]>
}

export class ApiError extends Error {
  readonly status: number
  readonly fieldErrors: Record<string, string[]>

  constructor(status: number, problem: ProblemDetails) {
    super(problem.title ?? 'Something went wrong. Please try again.')
    this.name = 'ApiError'
    this.status = status
    this.fieldErrors = problem.errors ?? {}
  }
}

async function send<T>(path: string, init: RequestInit): Promise<T> {
  let response: Response
  try {
    response = await fetch(path, init)
  } catch (cause) {
    throw new Error('FlowDesk could not be reached. Check your connection and try again.', { cause })
  }

  if (!response.ok) {
    const problem: ProblemDetails = await response.json().catch(() => ({}))
    throw new ApiError(response.status, problem)
  }

  return response.status === 204 ? (undefined as T) : response.json()
}

export function get<T>(path: string, signal?: AbortSignal): Promise<T> {
  return send<T>(path, { signal })
}

/** Fetches a fresh antiforgery token each time, because a token stops working after sign-in or sign-out. */
export async function post<T>(path: string, body?: unknown): Promise<T> {
  const { token } = await get<{ token: string }>('/api/auth/antiforgery')
  const headers: Record<string, string> = { 'X-XSRF-TOKEN': token }
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  return send<T>(path, {
    method: 'POST',
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  })
}
