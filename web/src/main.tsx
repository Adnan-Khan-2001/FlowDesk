import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { createBrowserRouter, Link } from 'react-router'
import { RouterProvider } from 'react-router/dom'
import { RequireRole } from './auth/RequireRole'
import { SessionProvider } from './auth/SessionProvider'
import { DashboardPage } from './dashboard/DashboardPage'
import './index.css'
import { AppShell } from './layout/AppShell'
import { NotificationsPage } from './notifications/NotificationsPage'
import { HomePage } from './pages/HomePage'
import { LoginPage } from './pages/LoginPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { EditRequestPage } from './requests/EditRequestPage'
import { NewRequestPage } from './requests/NewRequestPage'
import { RequestDetailPage } from './requests/RequestDetailPage'
import { RequestListPage } from './requests/RequestListPage'
import { EditTemplatePage, NewTemplatePage, TemplatesPage } from './templates/TemplatesPages'
import { primaryLinkStyle } from './ui/styles'

const myRequests = (
  <RequestListPage key="mine" view="Mine" title="My requests" emptyText="You have not made any requests yet.">
    <Link to="/requests/new" className={primaryLinkStyle}>
      New request
    </Link>
  </RequestListPage>
)

const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  {
    element: <AppShell />,
    children: [
      { path: '/', element: <HomePage /> },
      { path: '/dashboard', element: <DashboardPage /> },
      { path: '/notifications', element: <NotificationsPage /> },
      { path: '/requests/:id', element: <RequestDetailPage /> },
      {
        element: <RequireRole allow="Requester" />,
        children: [
          { path: '/requests', element: myRequests },
          { path: '/requests/new', element: <NewRequestPage /> },
          { path: '/requests/:id/edit', element: <EditRequestPage /> },
        ],
      },
      {
        element: <RequireRole allow="Approver" />,
        children: [
          {
            path: '/inbox',
            element: <RequestListPage key="inbox" view="Inbox" title="Approvals" emptyText="Nothing is waiting for your decision." />,
          },
        ],
      },
      {
        element: <RequireRole allow="Agent" />,
        children: [
          {
            path: '/queue',
            element: <RequestListPage key="queue" view="Queue" title="My work" emptyText="Nothing is assigned to you." />,
          },
        ],
      },
      {
        element: <RequireRole allow="Admin" />,
        children: [
          {
            path: '/all',
            element: <RequestListPage key="all" view="All" title="All requests" emptyText="There are no requests yet." />,
          },
          { path: '/templates', element: <TemplatesPage /> },
          { path: '/templates/new', element: <NewTemplatePage /> },
          { path: '/templates/:id', element: <EditTemplatePage /> },
        ],
      },
      { path: '*', element: <NotFoundPage /> },
    ],
  },
])

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <SessionProvider>
      <RouterProvider router={router} />
    </SessionProvider>
  </StrictMode>,
)
