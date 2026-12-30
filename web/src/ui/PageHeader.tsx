import type { ReactNode } from 'react'

/** The page's main heading, which also names the browser tab. */
export function PageHeader({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
      <title>{`${title} · FlowDesk`}</title>
      <h1 className="text-2xl font-semibold">{title}</h1>
      {children}
    </div>
  )
}
