import { Link } from 'react-router-dom'
import Seo from '../components/ui/Seo'

export default function NotFoundPage() {
  return (
    <section className="not-found">
      <Seo title="Page not found" noindex />
      <div>
        <p className="code">404</p>
        <h1 style={{ fontSize: 'var(--step-3)' }}>This page could not be found</h1>
        <p className="muted">The page may have moved, or the link may be incorrect.</p>
        <Link to="/" className="btn">Back to home</Link>
      </div>
    </section>
  )
}
