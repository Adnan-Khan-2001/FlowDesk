import { useState } from 'react'
import { Navigate, NavLink, Outlet } from 'react-router'
import { useSession } from '../auth/session'
import { Button } from '../ui/Button'
import { navigationFor } from './navigation'

export function AppShell() {
  const { state, signOut, retry } = useSession()
  const [error, setError] = useState<string | null>(null)

  if (state.status === 'loading') {
    return (
      <output className="block p-8 text-slate-600">Loading…</output>
    )
  }

  if (state.status === 'error') {
    return (
      <main className="p-8">
        <p role="alert">{state.message}</p>
        <Button onClick={retry} className="mt-4">
          Try again
        </Button>
      </main>
    )
  }

  if (state.status === 'signed-out') return <Navigate to="/login" replace />

  async function handleSignOut() {
    setError(null)
    try {
      await signOut()
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Could not sign out.')
    }
  }

  return (
    <div className="flex min-h-screen flex-col">
      <a
        href="#content"
        className="sr-only focus:not-sr-only focus:absolute focus:left-2 focus:top-2 focus:z-10 focus:bg-white focus:px-3 focus:py-2"
      >
        Skip to content
      </a>

      <header className="flex items-center justify-between gap-4 border-b border-slate-200 bg-white px-4 py-3">
        <span className="font-semibold text-teal-900">FlowDesk</span>
        <div className="flex min-w-0 items-center gap-3">
          <span className="truncate text-sm">{state.user.displayName}</span>
          <Button variant="secondary" onClick={handleSignOut} className="shrink-0">
            Sign out
          </Button>
        </div>
      </header>

      <div className="flex flex-1 flex-col md:flex-row">
        <nav aria-label="Main" className="border-b border-slate-200 bg-white p-3 md:w-56 md:border-r md:border-b-0">
          <ul className="flex gap-1 overflow-x-auto md:flex-col">
            {navigationFor(state.user.roles).map((item) => (
              <li key={item.to}>
                <NavLink
                  to={item.to}
                  end
                  className={({ isActive }) =>
                    `block rounded-md px-3 py-2 text-sm font-medium ${
                      isActive ? 'bg-teal-50 text-teal-900' : 'text-slate-700 hover:bg-slate-100'
                    }`
                  }
                >
                  {item.label}
                </NavLink>
              </li>
            ))}
          </ul>
        </nav>

        <main id="content" tabIndex={-1} className="flex-1 p-4 outline-none md:p-8">
          {error && (
            <p role="alert" className="mb-4 rounded-md border border-red-300 bg-red-50 px-3 py-2 text-sm text-red-900">
              {error}
            </p>
          )}
          <Outlet />
        </main>
      </div>
    </div>
  )
}
