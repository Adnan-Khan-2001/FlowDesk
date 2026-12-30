import { Link } from 'react-router'
import { PageHeader } from '../ui/PageHeader'
import { linkStyle } from '../ui/styles'

export function NotFoundPage() {
  return (
    <>
      <PageHeader title="Page not found" />
      <Link to="/" className={linkStyle}>
        Go to the home page
      </Link>
    </>
  )
}
