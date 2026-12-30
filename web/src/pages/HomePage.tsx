import { useSession } from '../auth/session'

export function HomePage() {
  const { state } = useSession()
  if (state.status !== 'signed-in') return null
  const { user } = state

  return (
    <>
      <h1 className="text-2xl font-semibold">Welcome, {user.displayName}</h1>
      <section aria-labelledby="access-heading" className="mt-6 max-w-xl rounded-lg border border-slate-200 bg-white p-5">
        <h2 id="access-heading" className="font-medium">
          Your access
        </h2>
        <dl className="mt-3 grid grid-cols-[8rem_1fr] gap-y-2 text-sm">
          <dt className="text-slate-600">Email</dt>
          <dd className="break-words">{user.userName}</dd>
          <dt className="text-slate-600">Roles</dt>
          <dd>{user.roles.join(', ')}</dd>
          {user.approverRoles.length > 0 && (
            <>
              <dt className="text-slate-600">Approves as</dt>
              <dd>{user.approverRoles.join(', ')}</dd>
            </>
          )}
        </dl>
      </section>
    </>
  )
}
