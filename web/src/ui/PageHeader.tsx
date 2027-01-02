import type { ReactNode } from 'react'

/** The page's main heading, which also names the browser tab. */
export function PageHeader({ title, children }: { title: string; children?: ReactNode }) {
  return (
    <div className="page-header">
      <title>{`${title} · FlowDesk`}</title>
      <h1 className="page-title">{title}</h1>
      {children}
    </div>
  )
}
