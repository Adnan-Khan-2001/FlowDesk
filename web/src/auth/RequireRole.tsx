import { Outlet } from 'react-router'
import { NotFoundPage } from '../pages/NotFoundPage'
import { useCurrentUser, type Role } from './session'

/** Hides pages that would only show errors to this user. The server still checks every call. */
export function RequireRole({ allow }: { allow: Role }) {
  const user = useCurrentUser()
  return user.roles.includes(allow) ? <Outlet /> : <NotFoundPage />
}
