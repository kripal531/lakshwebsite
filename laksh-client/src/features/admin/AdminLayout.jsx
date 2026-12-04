import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import Icon from '../../components/ui/Icon'
import { useAuth } from './auth/AuthContext'
import { ConfirmProvider, ToastProvider } from './components/AdminUi'
import '../../styles/admin.css'

const NAV = [
  { to: '/admin', label: 'Dashboard', icon: 'dashboard', end: true },
  { to: '/admin/enquiries', label: 'Enquiries', icon: 'inbox' },
  { to: '/admin/projects', label: 'Projects', icon: 'folder' },
  { to: '/admin/services', label: 'Services', icon: 'layers' },
  { to: '/admin/gallery', label: 'Gallery', icon: 'image' },
  { to: '/admin/testimonials', label: 'Testimonials', icon: 'quote' },
  { to: '/admin/faqs', label: 'FAQs', icon: 'help' },
  { to: '/admin/settings', label: 'Website settings', icon: 'settings' },
  { to: '/admin/users', label: 'Admin users', icon: 'users', adminOnly: true },
]

export default function AdminLayout() {
  const { user, logout, isAdmin } = useAuth()
  const [open, setOpen] = useState(false)
  const { pathname } = useLocation()
  const navigate = useNavigate()
  useEffect(() => setOpen(false), [pathname])

  const doLogout = async () => {
    await logout()
    navigate('/admin/login', { replace: true })
  }

  return (
    <ToastProvider>
      <ConfirmProvider>
        <title>Admin | Laksh Suthar</title>
        <meta name="robots" content="noindex,nofollow" />
        <div className="admin">
          <a href="#admin-main" className="skip-link">Skip to content</a>
          <aside className={`admin-side on-dark ${open ? 'is-open' : ''}`} aria-label="Admin navigation">
            <Link to="/admin" className="brand">
              <span className="brand__text">
                <span className="brand__name">Laksh Suthar</span>
                <span className="brand__tag">Admin panel</span>
              </span>
            </Link>
            <nav>
              <ul className="admin-nav">
                {NAV.filter((n) => !n.adminOnly || isAdmin).map((n) => (
                  <li key={n.to}><NavLink to={n.to} end={n.end}><Icon name={n.icon} />{n.label}</NavLink></li>
                ))}
              </ul>
            </nav>
            <div className="admin-side__foot">
              <a href="/" target="_blank" rel="noopener noreferrer"><Icon name="external" /> View website</a>
              <Link to="/admin/account"><Icon name="user" /> My account</Link>
              <button type="button" onClick={doLogout}><Icon name="logout" /> Sign out</button>
            </div>
          </aside>
          {open && <div className="admin-backdrop" onClick={() => setOpen(false)} aria-hidden="true" />}
          <div className="admin-main">
            <header className="admin-top">
              <button type="button" className="menu-toggle" onClick={() => setOpen(true)} aria-label="Open navigation"><Icon name="menu" /></button>
              <div className="admin-top__user">
                <Icon name="user" size={18} />
                <span>{user?.fullName} · {user?.role}</span>
              </div>
            </header>
            <main id="admin-main" className="admin-content" tabIndex={-1}>
              <Outlet />
            </main>
          </div>
        </div>
      </ConfirmProvider>
    </ToastProvider>
  )
}
