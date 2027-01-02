import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, NavLink, Outlet, useLocation } from 'react-router'
import { messageOf } from '../api'
import { useSession, type CurrentUser } from '../auth/session'
import type { Notification, Page } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage } from '../ui/Feedback'
import { secondaryLinkStyle } from '../ui/styles'
import { useApi } from '../useApi'
import { navigationFor } from './navigation'

export interface ShellContext {
  refreshUnread: () => void
}

export function AppShell() {
  const { state, retry } = useSession()

  switch (state.status) {
    case 'loading':
      return <output className="block p-8 text-slate-600">Loading…</output>
    case 'error':
      return (
        <main className="p-8">
          <p role="alert">{state.message}</p>
          <Button onClick={retry} className="mt-4">
            Try again
          </Button>
        </main>
      )
    case 'signed-out':
      return <Navigate to="/login" replace />
    case 'signed-in':
      return <SignedInShell user={state.user} />
  }
}

function SignedInShell({ user }: { user: CurrentUser }) {
  const { signOut } = useSession()
  const { pathname } = useLocation()
  const [error, setError] = useState<string | null>(null)
  const { data: unread, reload: refreshUnread } = useApi<Page<Notification>>('/api/notifications?unreadOnly=true&pageSize=1')
  const content = useRef<HTMLElement>(null)
  const lastPath = useRef(pathname)

  // On a page change, check for new notifications and move keyboard focus to the new page.
  useEffect(() => {
    if (lastPath.current === pathname) return
    lastPath.current = pathname
    refreshUnread()
    content.current?.focus()
  }, [pathname, refreshUnread])

  async function handleSignOut() {
    setError(null)
    try {
      await signOut()
    } catch (cause) {
      setError(messageOf(cause))
    }
  }

  const unreadCount = unread?.totalCount ?? 0

  return (
    <div className="flex min-h-screen flex-col">
      <a
        href="#content"
        className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-10 focus:bg-white focus:px-3 focus:py-2"
      >
        Skip to content
      </a>

      <header className="app-header">
        <Link to="/" className="brand">
          <span aria-hidden="true" className="brand-mark" />
          FlowDesk
        </Link>
        <div className="flex min-w-0 items-center gap-3">
          <div className="account"><span aria-hidden="true" className="avatar">{user.displayName.split(/\s+/).map((part) => part[0]).slice(0, 2).join('').toUpperCase()}</span><span className="hidden truncate text-sm font-medium sm:inline">{user.displayName}</span></div>
          <Link to="/notifications" className={secondaryLinkStyle}>
            Notifications
            {unreadCount > 0 && (
              <span className="ml-2 rounded-full bg-red-700 px-2 py-0.5 text-xs text-white">
                {unreadCount}
                <span className="sr-only"> unread</span>
              </span>
            )}
          </Link>
          <Button variant="secondary" onClick={handleSignOut} className="shrink-0">
            Sign out
          </Button>
        </div>
      </header>

      <div className="flex flex-1 flex-col md:flex-row">
        <nav aria-label="Main" className="workspace-nav">
          <p className="nav-label">Workspace</p>
          <ul className="flex gap-1 overflow-x-auto md:flex-col">
            {navigationFor(user.roles).map((item) => (
              <li key={item.to} className="shrink-0">
                <NavLink
                  to={item.to}
                  end={item.end}
                  className={({ isActive }) =>
                    `nav-link ${isActive ? 'active' : ''}`
                  }
                >
                  {item.label}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>

        <main ref={content} id="content" tabIndex={-1} className="workspace-main">
          {error && (
            <div className="mb-4">
              <ErrorMessage>{error}</ErrorMessage>
            </div>
          )}
          <Outlet context={{ refreshUnread } satisfies ShellContext} />
        </main>
      </div>
    </div>
  )
}
