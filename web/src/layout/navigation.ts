import type { Role } from '../auth/session'

interface NavItem {
  to: string
  label: string
  /** Leave out to show the item to everyone who is signed in. */
  roles?: Role[]
}

/** Pages appear here only once they exist. The server enforces access; this only controls what is shown. */
const items: NavItem[] = [{ to: '/', label: 'Home' }]

export function navigationFor(roles: Role[]): NavItem[] {
  return items.filter((item) => !item.roles || item.roles.some((role) => roles.includes(role)))
}
