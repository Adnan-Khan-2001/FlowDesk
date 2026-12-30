import type { Role } from '../auth/session'

interface NavItem {
  to: string
  label: string
  /** Leave out to show the item to everyone who is signed in. */
  role?: Role
  /** Highlight the item only on its own page, not on the pages below it. */
  end?: boolean
}

/** The server enforces access. This only controls what is shown. */
const items: NavItem[] = [
  { to: '/', label: 'Home', end: true },
  { to: '/dashboard', label: 'Dashboard' },
  // Approvers and agents open other people's requests under the same address.
  { to: '/requests', label: 'My requests', role: 'Requester', end: true },
  { to: '/inbox', label: 'Approvals', role: 'Approver' },
  { to: '/queue', label: 'My work', role: 'Agent' },
  { to: '/all', label: 'All requests', role: 'Admin' },
  { to: '/templates', label: 'Request types', role: 'Admin' },
]

export function navigationFor(roles: Role[]): NavItem[] {
  return items.filter((item) => !item.role || roles.includes(item.role))
}
