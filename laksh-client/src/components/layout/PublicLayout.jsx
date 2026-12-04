import { useEffect, useState } from 'react'
import { Link, NavLink, Outlet, useLocation } from 'react-router-dom'
import Icon from '../ui/Icon'
import { useSite } from '../../features/site/SiteContext'
import { telHref, waHref } from '../../lib/format'

const NAV = [
  { to: '/', label: 'Home', end: true },
  { to: '/about', label: 'About' },
  { to: '/services', label: 'Services' },
  { to: '/projects', label: 'Projects' },
  { to: '/gallery', label: 'Gallery' },
  { to: '/faqs', label: 'FAQs' },
  { to: '/contact', label: 'Contact' },
]

function Brand({ settings }) {
  return (
    <Link to="/" className="brand" aria-label={`${settings?.businessName || 'Laksh Suthar'} — home`}>
      <span className="brand__mark" aria-hidden="true">
        {settings?.logoUrl ? (
          <img src={settings.logoUrl} alt="" />
        ) : (
          <svg viewBox="0 0 40 40" fill="none" stroke="currentColor" strokeWidth="1.3">
            <rect x="0.65" y="0.65" width="38.7" height="38.7" stroke="#B08D57" />
            <path d="M9 32V17l11-8 11 8v15" />
            <path d="M16 32v-8a4 4 0 0 1 8 0v8" stroke="#B08D57" />
          </svg>
        )}
      </span>
      <span className="brand__text">
        <span className="brand__name">{settings?.businessName || 'Laksh Suthar'}</span>
        <span className="brand__tag">Contractor &amp; Builder</span>
      </span>
    </Link>
  )
}

function Header({ darkHero }) {
  const { settings } = useSite()
  const [scrolled, setScrolled] = useState(false)
  const [open, setOpen] = useState(false)
  const { pathname } = useLocation()

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 24)
    onScroll()
    window.addEventListener('scroll', onScroll, { passive: true })
    return () => window.removeEventListener('scroll', onScroll)
  }, [])
  useEffect(() => setOpen(false), [pathname])
  useEffect(() => {
    if (!open) return
    const onKey = (e) => e.key === 'Escape' && setOpen(false)
    document.addEventListener('keydown', onKey)
    document.body.style.overflow = 'hidden'
    return () => { document.removeEventListener('keydown', onKey); document.body.style.overflow = '' }
  }, [open])

  return (
    <header className={`site-header ${darkHero ? 'is-dark' : ''} ${scrolled ? 'is-scrolled' : ''}`}>
      <div className="container site-header__inner">
        <Brand settings={settings} />
        <nav className="nav" aria-label="Main">
          <ul>
            {NAV.map((n) => (
              <li key={n.to}><NavLink to={n.to} end={n.end}>{n.label}</NavLink></li>
            ))}
          </ul>
        </nav>
        <Link to="/contact" className="btn btn--sm header-cta">Discuss your project</Link>
        <button type="button" className="menu-toggle" aria-expanded={open} aria-controls="mobile-menu" onClick={() => setOpen(true)}>
          <Icon name="menu" /><span className="sr-only">Open menu</span>
        </button>
      </div>
      {open && (
        <div id="mobile-menu" className="mobile-menu" role="dialog" aria-modal="true" aria-label="Menu">
          <div className="mobile-menu__top">
            <Brand settings={settings} />
            <button type="button" className="menu-toggle" onClick={() => setOpen(false)} autoFocus>
              <Icon name="close" /><span className="sr-only">Close menu</span>
            </button>
          </div>
          <nav aria-label="Mobile">
            <ul>
              {NAV.map((n) => (
                <li key={n.to}><NavLink to={n.to} end={n.end} className="mobile-link">{n.label}</NavLink></li>
              ))}
            </ul>
          </nav>
          <Link to="/contact" className="btn btn--gold btn--block">Discuss your project</Link>
        </div>
      )}
    </header>
  )
}

function MobileBar() {
  const { settings } = useSite()
  const tel = telHref(settings?.phone)
  const wa = waHref(settings?.whatsAppNumber, 'Hello, I would like to discuss a construction project.')
  return (
    <div className="mobile-bar" aria-label="Quick contact">
      {tel && <a href={tel}><Icon name="phone" /> Call</a>}
      {wa && <a href={wa} target="_blank" rel="noopener noreferrer"><Icon name="whatsapp" /> WhatsApp</a>}
      <Link to="/contact" className="primary"><Icon name="chat" /> Enquire</Link>
    </div>
  )
}

function Footer() {
  const { settings, services, serviceAreas } = useSite()
  const social = [
    ['facebook', settings?.facebookUrl, 'Facebook'], ['instagram', settings?.instagramUrl, 'Instagram'],
    ['youtube', settings?.youTubeUrl, 'YouTube'], ['linkedin', settings?.linkedInUrl, 'LinkedIn'],
  ].filter(([, url]) => url)
  const year = new Date().getFullYear()
  return (
    <footer className="site-footer">
      <div className="container footer-grid">
        <div>
          <Brand settings={settings} />
          <p>{settings?.footerText || 'Contractor & builder serving Dungarpur, Rajasthan.'}</p>
          {social.length > 0 && (
            <div className="socials">
              {social.map(([icon, url, label]) => (
                <a key={icon} href={url} target="_blank" rel="noopener noreferrer" aria-label={label}><Icon name={icon} /></a>
              ))}
            </div>
          )}
        </div>
        <div>
          <h2>Explore</h2>
          <ul>{NAV.slice(1).map((n) => <li key={n.to}><Link to={n.to}>{n.label}</Link></li>)}</ul>
        </div>
        <div>
          <h2>Services</h2>
          <ul>{services.slice(0, 6).map((s) => <li key={s.id}><Link to={`/services/${s.slug}`}>{s.title}</Link></li>)}</ul>
        </div>
        <div>
          <h2>Contact</h2>
          <ul>
            {settings?.phone && <li><a href={telHref(settings.phone)}>{settings.phone}</a></li>}
            {settings?.email && <li><a href={`mailto:${settings.email}`}>{settings.email}</a></li>}
            {settings?.address && <li style={{ whiteSpace: 'pre-line' }}>{settings.address}</li>}
            {settings?.businessHours && <li style={{ whiteSpace: 'pre-line' }}>{settings.businessHours}</li>}
            {serviceAreas.length > 0 && <li>Serving: {serviceAreas.join(', ')}</li>}
            <li><Link to="/contact">Send an enquiry →</Link></li>
          </ul>
        </div>
      </div>
      <div className="container footer-bottom">
        <span>© {year} {settings?.businessName || 'Laksh Suthar'}. All rights reserved.</span>
        <span><Link to="/privacy">Privacy</Link></span>
      </div>
    </footer>
  )
}

export default function PublicLayout() {
  const { pathname } = useLocation()
  useEffect(() => { window.scrollTo(0, 0) }, [pathname])
  return (
    <>
      <a href="#main" className="skip-link">Skip to content</a>
      {/* Every public page opens with a dark hero, so the header starts light-on-dark. */}
      <Header darkHero />
      <main id="main" tabIndex={-1}>
        <Outlet />
      </main>
      <Footer />
      <MobileBar />
    </>
  )
}
