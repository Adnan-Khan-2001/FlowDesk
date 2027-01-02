import { useState, type FormEvent } from 'react'
import { Navigate } from 'react-router'
import { useSession } from '../auth/session'
import { Button } from '../ui/Button'

const inputStyle = 'field'

export function LoginPage() {
  const { state, signIn } = useSession()
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  if (state.status === 'signed-in') return <Navigate to="/" replace />

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const form = new FormData(event.currentTarget)
    setBusy(true)
    setError(null)
    try {
      await signIn(String(form.get('userName')), String(form.get('password')))
    } catch (cause) {
      setError(cause instanceof Error ? cause.message : 'Something went wrong.')
      setBusy(false)
    }
  }

  return (
    <main className="login-shell">
      <aside className="login-intro" aria-label="FlowDesk product overview">
        <div className="brand"><span className="brand-mark" aria-hidden="true" />FlowDesk</div>
        <div className="my-10">
          <p className="login-tagline">Keep every request moving.</p>
          <p className="mt-4 max-w-md text-base leading-relaxed">A single workspace for submitting requests, reviewing approvals and completing work.</p>
          <ol className="mt-8 hidden max-w-md gap-3 md:grid">
            <li className="login-step"><span aria-hidden="true">1</span>Submit a request</li>
            <li className="login-step"><span aria-hidden="true">2</span>Review and approve</li>
            <li className="login-step"><span aria-hidden="true">3</span>Assign and complete</li>
          </ol>
        </div>
        <p className="text-xs">Personal demonstration project</p>
      </aside>
      <div className="login-content">
        <div className="login-form">
          <title>Sign in · FlowDesk</title>
          <h1 className="page-title">Sign in to FlowDesk</h1>
          <p className="mt-1 text-sm text-slate-600">Request and approval management</p>

          <form onSubmit={handleSubmit} className="mt-6 space-y-4">
            <div>
              <label htmlFor="userName" className="text-sm font-medium">
                Email
              </label>
              <input id="userName" name="userName" type="email" autoComplete="username" required className={inputStyle} />
            </div>
            <div>
              <label htmlFor="password" className="text-sm font-medium">
                Password
              </label>
              <input
                id="password"
                name="password"
                type="password"
                autoComplete="current-password"
                required
                className={inputStyle}
              />
            </div>
            {error && (
              <p role="alert" className="rounded-md border border-red-300 bg-red-50 px-3 py-2 text-sm text-red-900">
                {error}
              </p>
            )}
            <Button type="submit" disabled={busy} className="w-full">
              {busy ? 'Signing in…' : 'Sign in'}
            </Button>
          </form>

          <p className="mt-8 text-xs text-slate-600">
            All accounts and data are synthetic.
          </p>
        </div>
      </div>
    </main>
  )
}
