import { useEffect, useMemo, useState, type ReactNode } from 'react'
import { ApiError, get, messageOf, post, sessionEndedEvent } from '../api'
import { SessionContext, type CurrentUser, type Session, type SessionState } from './session'

export function SessionProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<SessionState>({ status: 'loading' })
  const [attempt, setAttempt] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    get<CurrentUser>('/api/auth/me', controller.signal)
      .then((user) => setState({ status: 'signed-in', user }))
      .catch((error: unknown) => {
        if (controller.signal.aborted) return
        if (error instanceof ApiError && error.status === 401) {
          setState({ status: 'signed-out' })
        } else {
          setState({ status: 'error', message: messageOf(error) })
        }
      })
    return () => controller.abort()
  }, [attempt])

  useEffect(() => {
    const handleEnded = () => setState({ status: 'signed-out' })
    window.addEventListener(sessionEndedEvent, handleEnded)
    return () => window.removeEventListener(sessionEndedEvent, handleEnded)
  }, [])

  const session = useMemo<Session>(
    () => ({
      state,
      signIn: async (userName, password) => {
        const user = await post<CurrentUser>('/api/auth/login', { userName, password })
        setState({ status: 'signed-in', user })
      },
      signOut: async () => {
        await post('/api/auth/logout')
        setState({ status: 'signed-out' })
      },
      retry: () => {
        setState({ status: 'loading' })
        setAttempt((n) => n + 1)
      },
    }),
    [state],
  )

  return <SessionContext value={session}>{children}</SessionContext>
}
