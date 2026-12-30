import type { ReactNode } from 'react'
import { Link } from 'react-router'
import { useCurrentUser } from '../auth/session'
import { statusLabels } from '../labels'
import type { Dashboard } from '../types'
import { Button } from '../ui/Button'
import { DateFilters } from '../ui/DateFilters'
import { LoadError, Loading } from '../ui/Feedback'
import { PageHeader } from '../ui/PageHeader'
import { cardStyle, linkStyle } from '../ui/styles'
import { useApi } from '../useApi'
import { useFilters } from '../useFilters'

export function DashboardPage() {
  const user = useCurrentUser()
  const isAdmin = user.roles.includes('Admin')
  const { query, value, setFilter, clear } = useFilters(['createdFrom', 'createdTo'])
  const { data, error, reload } = useApi<Dashboard>(`/api/dashboard?${query}`)

  /** Admins can open the requests behind a figure. Others have no page that lists everything they can see. */
  function listLink(name: string, filter: string): string | undefined {
    if (!isAdmin) return undefined
    const params = new URLSearchParams(query)
    params.set(name, filter)
    return `/all?${params}`
  }
  const overdueLink = listLink('overdue', 'true')

  return (
    <>
      <PageHeader title="Dashboard" />
      {!isAdmin && <p className="mb-4 text-sm text-slate-700">These figures count only the requests you can see.</p>}

      <search className="mb-6 flex flex-wrap items-end gap-3">
        <DateFilters value={value} setFilter={setFilter} />
        {query.size > 0 && (
          <Button variant="secondary" onClick={clear}>
            Show all dates
          </Button>
        )}
      </search>

      {error ? (
        <LoadError error={error} onRetry={reload} />
      ) : !data ? (
        <Loading />
      ) : (
        <div className="space-y-6">
          <dl className="grid grid-cols-2 gap-4 lg:grid-cols-4">
            <Tile label="All requests">{data.total}</Tile>
            <Tile label="Open">{data.open}</Tile>
            <Tile label="Overdue" note={data.open > 0 ? `${percent(data.overdue, data.open)} of open requests` : undefined}>
              {overdueLink && data.overdue > 0 ? (
                <Link to={overdueLink} className={linkStyle}>
                  {data.overdue}
                </Link>
              ) : (
                data.overdue
              )}
            </Tile>
            <Tile label="Median time to complete" note={data.medianCycleHours === null ? undefined : 'From submission to completion'}>
              {formatHours(data.medianCycleHours)}
            </Tile>
          </dl>
          <div className="grid items-start gap-6 lg:grid-cols-2">
            <BarTable
              title="Requests by status"
              category="Status"
              total={data.total}
              rows={data.byStatus.map((s) => ({ label: statusLabels[s.status], count: s.count, to: listLink('status', s.status) }))}
            />
            <BarTable
              title="Requests by type"
              category="Type"
              total={data.total}
              rows={data.byType.map((t) => ({ label: t.name, count: t.count, to: listLink('typeId', t.typeId) }))}
            />
          </div>
        </div>
      )}
    </>
  )
}

function percent(part: number, whole: number): string {
  return whole === 0 ? '0%' : `${Math.round((part / whole) * 100)}%`
}

function formatHours(hours: number | null): string {
  if (hours === null) return 'No data'
  return hours < 48 ? `${hours} hours` : `${(hours / 24).toFixed(1)} days`
}

function Tile({ label, note, children }: { label: string; note?: string; children: ReactNode }) {
  return (
    <div className={cardStyle}>
      <dt className="text-sm text-slate-700">{label}</dt>
      <dd className="mt-1 text-2xl font-semibold">{children}</dd>
      {note && <dd className="mt-1 text-xs text-slate-600">{note}</dd>}
    </div>
  )
}

interface BarRow {
  label: string
  count: number
  to?: string
}

/** A bar chart built as a table, so every value is readable without the bars. */
function BarTable({ title, category, total, rows }: { title: string; category: string; total: number; rows: BarRow[] }) {
  const largest = Math.max(1, ...rows.map((row) => row.count))
  return (
    <section className={cardStyle}>
      <table className="w-full text-left text-sm">
        <caption className="mb-3 text-left text-base font-medium">{title}</caption>
        <thead className="sr-only">
          <tr>
            <th scope="col">{category}</th>
            <th scope="col">Requests</th>
            <th scope="col">Share</th>
          </tr>
        </thead>
        <tbody>
          {rows.length === 0 && (
            <tr>
              <td colSpan={3} className="text-slate-700">
                No requests in this period.
              </td>
            </tr>
          )}
          {rows.map((row) => (
            <tr key={row.label} className="hover:bg-slate-50">
              <th scope="row" className="w-2/5 py-1.5 pr-3 font-normal break-words">
                {row.to && row.count > 0 ? (
                  <Link to={row.to} className={linkStyle}>
                    {row.label}
                  </Link>
                ) : (
                  row.label
                )}
              </th>
              <td className="py-1.5">
                <div className="grid grid-cols-[1fr_2rem] items-center gap-2 text-right tabular-nums">
                  <div className="border-l border-slate-300" aria-hidden="true">
                    <div className="h-3 rounded-r-sm bg-teal-700" style={{ width: `${(row.count / largest) * 100}%` }} />
                  </div>
                  {row.count}
                </div>
              </td>
              <td className="w-12 py-1.5 text-right text-slate-600 tabular-nums">{percent(row.count, total)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  )
}
