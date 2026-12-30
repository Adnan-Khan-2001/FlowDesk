import { Link } from 'react-router'

export function NotFoundPage() {
  return (
    <>
      <h1 className="text-2xl font-semibold">Page not found</h1>
      <p className="mt-2">
        <Link to="/" className="text-teal-800 underline">
          Go to the home page
        </Link>
      </p>
    </>
  )
}
