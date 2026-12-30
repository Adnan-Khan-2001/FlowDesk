import { createContext, useContext } from 'react'

export type Role = 'Requester' | 'Approver' | 'Agent' | 'Admin'

export interface CurrentUser {
  id: string
  userName: string
  displayName: string
  roles: Role[]
  approverRoles: string[]
}

export type SessionState =
  | { status: 'loading' }
  | { status: 'error'; message: string }
  | { status: 'signed-out' }
  | { status: 'signed-in'; user: CurrentUser }

export interface Session {
  state: SessionState
  signIn: (userName: string, password: string) => Promise<void>
  signOut: () => Promise<void>
  retry: () => void
}

export const SessionContext = createContext<Session | null>(null)

export function useSession(): Session {
  const session = useContext(SessionContext)
  if (!session) throw new Error('useSession must be used inside SessionProvider')
  return session
}

/** For pages inside the app shell, which renders only when someone is signed in. */
export function useCurrentUser(): CurrentUser {
  const { state } = useSession()
  if (state.status !== 'signed-in') throw new Error('useCurrentUser needs a signed-in user')
  return state.user
}
