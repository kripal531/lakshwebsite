import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from './AuthContext'
import { HeroArt } from '../../../components/ui/Blocks'
import '../../../styles/admin.css'

export default function LoginPage() {
  const { user, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState(null)
  const [busy, setBusy] = useState(false)

  if (user) return <Navigate to={location.state?.from || '/admin'} replace />

  const onSubmit = async (e) => {
    e.preventDefault()
    setError(null)
    if (!email || !password) { setError('Please enter your email and password.'); return }
    setBusy(true)
    try {
      await login(email, password)
      navigate(location.state?.from || '/admin', { replace: true })
    } catch (err) {
      setError(err.message)
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="login-page">
      <title>Sign in | Admin</title>
      <meta name="robots" content="noindex,nofollow" />
      <div className="hero__grid" aria-hidden="true" />
      <div className="hero__art" aria-hidden="true" style={{ opacity: 0.4 }}><HeroArt /></div>
      <main className="login-card">
        <p className="eyebrow">Laksh Suthar</p>
        <h1>Admin sign in</h1>
        <p className="muted" style={{ marginBottom: 'var(--space-5)' }}>Manage projects, services, enquiries and website content.</p>
        <form onSubmit={onSubmit} noValidate style={{ display: 'grid', gap: 'var(--space-4)' }}>
          {error && <div className="alert alert--error" role="alert">{error}</div>}
          <div className="field">
            <label htmlFor="email">Email</label>
            <input id="email" type="email" className="input" autoComplete="username" value={email} onChange={(e) => setEmail(e.target.value)} required />
          </div>
          <div className="field">
            <label htmlFor="password">Password</label>
            <input id="password" type="password" className="input" autoComplete="current-password" value={password} onChange={(e) => setPassword(e.target.value)} required />
          </div>
          <button type="submit" className="btn btn--block" disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</button>
        </form>
      </main>
    </div>
  )
}
