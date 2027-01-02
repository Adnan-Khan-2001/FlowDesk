import { Link } from 'react-router'
import { messageOf } from '../api'
import { useCurrentUser, type Role } from '../auth/session'
import { approverRoleLabels } from '../labels'
import type { ApproverRole, Page, RequestSummary } from '../types'
import { PageHeader } from '../ui/PageHeader'
import { cardStyle, linkStyle, primaryLinkStyle } from '../ui/styles'
import { useApi } from '../useApi'

interface Card {
  role: Role
  label: string
  query: string
  to: string
  linkText: string
}

const open = 'status=Submitted&status=InReview&status=Approved&status=InProgress'

const cards: Card[] = [
  { role: 'Requester', label: 'My open requests', query: `view=Mine&${open}`, to: '/requests', linkText: 'See my requests' },
  { role: 'Approver', label: 'Waiting for my decision', query: 'view=Inbox', to: '/inbox', linkText: 'Go to approvals' },
  {
    role: 'Agent',
    label: 'My unfinished work',
    query: 'view=Queue&status=Approved&status=InProgress',
    to: '/queue',
    linkText: 'Go to my work',
  },
  { role: 'Admin', label: 'Approved, not started', query: 'view=All&status=Approved', to: '/all?status=Approved', linkText: 'Review and assign' },
  { role: 'Admin', label: 'Overdue requests', query: 'view=All&overdue=true', to: '/all?overdue=true', linkText: 'See overdue requests' },
]

export function HomePage() {
  const user = useCurrentUser()
  const approvesAs = user.approverRoles.map((role) => approverRoleLabels[role as ApproverRole])

  return (
    <>
      <PageHeader title={`Welcome, ${user.displayName}`}>
        {user.roles.includes('Requester') && (
          <Link to="/requests/new" className={primaryLinkStyle}>
            New request
          </Link>
        )}
      </PageHeader>
      <p className="mb-6 text-sm text-slate-600">Your request queues and outstanding work, based on your assigned roles.</p>
      <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
        {cards
          .filter((card) => user.roles.includes(card.role))
          .map((card) => (
            <CountCard key={card.label} card={card} />
          ))}
      </ul>
      <p className="mt-6 text-sm text-slate-600">
        Your roles: {user.roles.join(', ')}
        {approvesAs.length > 0 && `. You approve as ${approvesAs.join(', ')}`}.
      </p>
    </>
  )
}

function CountCard({ card }: { card: Card }) {
  const { data, error } = useApi<Page<RequestSummary>>(`/api/requests?${card.query}&pageSize=1`)
  return (
    <li className={`${cardStyle} flex flex-col items-start gap-2`}>
      <h2 className="text-sm text-slate-700">{card.label}</h2>
      {error ? (
        <p className="my-2 text-sm text-red-800">{messageOf(error)}</p>
      ) : (
        <p className="my-1 text-4xl font-bold tracking-tight tabular-nums">{data ? data.totalCount : '…'}</p>
      )}
      <Link to={card.to} className={`text-sm ${linkStyle}`}>
        {card.linkText}
      </Link>
    </li>
  )
}
