import type { Role } from '../auth/session'

interface NavItem {
  to: string
  label: string
  /** Leave out to show the item to everyone who is signed in. */
  role?: Role
}

/** The server enforces access. This only controls what is shown. */
const items: NavItem[] = [
  { to: '/', label: 'Home' },
  { to: '/dashboard', label: 'Dashboard' },
  { to: '/requests', label: 'My requests', role: 'Requester' },
  { to: '/inbox', label: 'Approvals', role: 'Approver' },
  { to: '/queue', label: 'My work', role: 'Agent' },
  { to: '/all', label: 'All requests', role: 'Admin' },
  { to: '/templates', label: 'Request types', role: 'Admin' },
]

export function navigationFor(roles: Role[]): NavItem[] {
  return items.filter((item) => !item.role || roles.includes(item.role))
}
