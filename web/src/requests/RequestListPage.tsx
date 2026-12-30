import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { formatDateTime, priorities, statusLabels } from '../labels'
import type { Page, RequestStatus, RequestSummary, RequestType } from '../types'
import { DateFilters } from '../ui/DateFilters'
import { LoadError, Loading } from '../ui/Feedback'
import { SelectField } from '../ui/FormFields'
import { PageHeader } from '../ui/PageHeader'
import { Pager } from '../ui/Pager'
import { OverdueChip, StatusChip } from '../ui/StatusChip'
import { linkStyle } from '../ui/styles'
import { useApi } from '../useApi'
import { useFilters } from '../useFilters'

interface RequestListPageProps {
  title: string
  view: 'Mine' | 'Inbox' | 'Queue' | 'All'
  emptyText: string
  children?: ReactNode
}

const conditions = ['status', 'priority', 'overdue', 'typeId', 'createdFrom', 'createdTo']

export function RequestListPage({ title, view, emptyText, children }: RequestListPageProps) {
  const { query, value, setFilter } = useFilters([...conditions, 'sort', 'page'])
  query.set('view', view)
  const { data, error, reload } = useApi<Page<RequestSummary>>(`/api/requests?${query}`)
  const { data: types } = useApi<Page<RequestType>>('/api/request-types?pageSize=100')
  const isFiltered = conditions.some((name) => value(name))

  return (
    <>
      <PageHeader title={title}>{children}</PageHeader>

      <search className="mb-4 grid grid-cols-2 gap-3 md:max-w-3xl md:grid-cols-4">
        <SelectField label="Status" markOptional={false} value={value('status')} onChange={(e) => setFilter('status', e.target.value)}>
          <option value="">Any</option>
          {(Object.keys(statusLabels) as RequestStatus[]).map((status) => (
            <option key={status} value={status}>
              {statusLabels[status]}
            </option>
          ))}
        </SelectField>
        <SelectField label="Priority" markOptional={false} value={value('priority')} onChange={(e) => setFilter('priority', e.target.value)}>
          <option value="">Any</option>
          {priorities.map((priority) => (
            <option key={priority}>{priority}</option>
          ))}
        </SelectField>
        <SelectField label="Due" markOptional={false} value={value('overdue')} onChange={(e) => setFilter('overdue', e.target.value)}>
          <option value="">Any</option>
          <option value="true">Overdue</option>
          <option value="false">Not overdue</option>
        </SelectField>
        <SelectField label="Type" markOptional={false} value={value('typeId')} onChange={(e) => setFilter('typeId', e.target.value)}>
          <option value="">Any</option>
          {types?.items.map((type) => (
            <option key={type.id} value={type.id}>
              {type.name}
            </option>
          ))}
        </SelectField>
        <DateFilters value={value} setFilter={setFilter} />
        <SelectField label="Sort by" markOptional={false} value={value('sort')} onChange={(e) => setFilter('sort', e.target.value)}>
          <option value="">Newest first</option>
          <option value="createdAt">Oldest first</option>
          <option value="dueAt">Due date</option>
          <option value="-priority">Highest priority</option>
        </SelectField>
      </search>

      {error ? (
        <LoadError error={error} onRetry={reload} />
      ) : !data ? (
        <Loading />
      ) : data.items.length === 0 ? (
        <p className="rounded-lg border border-dashed border-slate-300 p-6 text-slate-700">
          {isFiltered ? 'No requests match these filters.' : emptyText}
        </p>
      ) : (
        <>
          <p className="mb-2 text-sm text-slate-700">{data.totalCount === 1 ? '1 request' : `${data.totalCount} requests`}</p>
          <RequestTable requests={data.items} showRequester={view !== 'Mine'} />
          <Pager {...data} onChange={(page) => setFilter('page', String(page))} />
        </>
      )}
    </>
  )
}

function RequestTable({ requests, showRequester }: { requests: RequestSummary[]; showRequester: boolean }) {
  const cell = 'px-4 py-3 align-top'
  return (
    // Focusable, so keyboard users can scroll a table that is wider than the screen.
    // oxlint-disable-next-line jsx-a11y/no-noninteractive-tabindex
    <section aria-label="Requests" tabIndex={0} className="relative overflow-x-auto rounded-lg border border-slate-200 bg-white">
      <table className="w-full text-left text-sm">
        <thead className="border-b border-slate-200 bg-slate-50 text-slate-700">
          <tr>
            <th scope="col" className={cell}>
              Request
            </th>
            <th scope="col" className={cell}>
              Status
            </th>
            {showRequester && (
              <th scope="col" className={cell}>
                Requester
              </th>
            )}
            <th scope="col" className={cell}>
              Priority
            </th>
            <th scope="col" className={cell}>
              Due
            </th>
            <th scope="col" className={cell}>
              Assigned to
            </th>
          </tr>
        </thead>
        <tbody>
          {requests.map((request) => (
            <tr key={request.id} className="border-b border-slate-100 last:border-0">
              <th scope="row" className={`${cell} font-normal`}>
                <Link to={`/requests/${request.id}`} className={linkStyle}>
                  {request.typeName} #{request.number}
                </Link>
              </th>
              <td className={cell}>
                <StatusChip status={request.status} />
              </td>
              {showRequester && <td className={cell}>{request.requester.displayName}</td>}
              <td className={cell}>{request.priority}</td>
              <td className={`${cell} whitespace-nowrap`}>
                {request.dueAt ? formatDateTime(request.dueAt) : 'Not submitted'} {request.isOverdue && <OverdueChip />}
              </td>
              <td className={cell}>{request.assignee?.displayName ?? 'Nobody'}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
