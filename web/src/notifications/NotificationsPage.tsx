import { useState } from 'react'
import { Link, useOutletContext } from 'react-router'
import { messageOf, post } from '../api'
import { formatDateTime } from '../labels'
import type { ShellContext } from '../layout/AppShell'
import type { Notification, Page } from '../types'
import { Button } from '../ui/Button'
import { ErrorMessage, LoadError, Loading } from '../ui/Feedback'
import { PageHeader } from '../ui/PageHeader'
import { Pager } from '../ui/Pager'
import { linkStyle } from '../ui/styles'
import { useApi } from '../useApi'

export function NotificationsPage() {
  const { refreshUnread } = useOutletContext<ShellContext>()
  const [page, setPage] = useState(1)
  const [message, setMessage] = useState<string | null>(null)
  const { data, error, reload } = useApi<Page<Notification>>(`/api/notifications?page=${page}`)

  async function markRead(id: string) {
    setMessage(null)
    try {
      await post(`/api/notifications/${id}/read`)
      reload()
      refreshUnread()
    } catch (cause) {
      setMessage(messageOf(cause))
    }
  }

  return (
    <>
      <PageHeader title="Notifications" />
      {message && <ErrorMessage>{message}</ErrorMessage>}
      {error ? (
        <LoadError error={error} onRetry={reload} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <p>You have no notifications.</p>
      ) : (
        <>
          <ul className="max-w-3xl divide-y divide-slate-200 rounded-lg border border-slate-200 bg-white">
            {data.items.map((notification) => (
              <li key={notification.id} className="flex flex-wrap items-center justify-between gap-3 px-4 py-3 text-sm">
                <div>
                  <Link
                    to={`/requests/${notification.requestId}`}
                    className={linkStyle}
                    onClick={() => {
                      if (!notification.readAt) void markRead(notification.id)
                    }}
                  >
                    {notification.message}
                  </Link>
                  <p className="text-slate-600">
                    {formatDateTime(notification.createdAt)}
                    {!notification.readAt && <strong className="text-slate-900"> · Unread</strong>}
                  </p>
                </div>
                {!notification.readAt && (
                  <Button variant="secondary" onClick={() => markRead(notification.id)}>
                    Mark as read
                  </Button>
                )}
              </li>
            ))}
          </ul>
          <Pager {...data} onChange={setPage} />
        </>
      )}
    </>
  )
}
