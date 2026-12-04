import { Link } from 'react-router-dom'
import Icon from './Icon'
import { useSite } from '../../features/site/SiteContext'
import { waHref } from '../../lib/format'

/** Original line drawing: a stepped Rajasthani elevation with jharokha arches and chhatri domes. */
export function HeroArt() {
  return (
    <svg viewBox="0 0 900 560" fill="none" aria-hidden="true">
      <g stroke="#C9A96E" strokeWidth="1" opacity="0.55">
        <path d="M60 560V300h180v260M240 560V220h260v340M500 560V260h200v300M700 560V340h140v220" />
        <path d="M300 220c0-50 40-90 70-110 30 20 70 60 70 110" />
        <path d="M370 110V80M362 80h16" />
        <path d="M540 260c0-36 28-64 50-78 22 14 50 42 50 78" />
        <path d="M590 182v-22" />
        <path d="M100 300c0-28 22-50 40-60 18 10 40 32 40 60" />
      </g>
      <g stroke="#C9A96E" strokeWidth="0.8" opacity="0.4">
        <path d="M280 560V420a40 40 0 0 1 80 0v140M380 560V420a40 40 0 0 1 80 0v140" />
        <path d="M270 300h220M270 312h220M520 330h160M520 342h160M80 360h140" />
        <path d="M290 270h40v30h-40zM350 270h40v30h-40zM410 270h40v30h-40z" />
        <path d="M300 360a20 20 0 0 1 40 0v30h-40zM420 360a20 20 0 0 1 40 0v30h-40z" />
        <path d="M540 400a25 25 0 0 1 50 0v40h-50zM610 400a25 25 0 0 1 50 0v40h-50z" />
        <path d="M100 420a20 20 0 0 1 40 0v40h-40zM160 420a20 20 0 0 1 40 0v40h-40z" />
        <path d="M730 380h80v40h-80zM730 450h80v40h-80z" />
      </g>
      <g stroke="#C9A96E" strokeWidth="0.6" opacity="0.25" strokeDasharray="2 6">
        <path d="M0 220h900M0 300h900M370 0v560M590 0v560" />
      </g>
    </svg>
  )
}

export function PageHero({ eyebrow, title, lead, crumbs = [] }) {
  return (
    <section className="page-hero on-dark">
      <div className="hero__grid" aria-hidden="true" />
      <div className="hero__art" aria-hidden="true" style={{ opacity: 0.45, width: 'min(52vw, 700px)' }}><HeroArt /></div>
      <div className="container">
        {crumbs.length > 0 && (
          <nav className="breadcrumbs" aria-label="Breadcrumb">
            <ol>
              <li><Link to="/">Home</Link></li>
              {crumbs.map((c, i) => (
                <li key={i} aria-current={i === crumbs.length - 1 ? 'page' : undefined}>
                  {c.to ? <Link to={c.to}>{c.label}</Link> : c.label}
                </li>
              ))}
            </ol>
          </nav>
        )}
        {eyebrow && <p className="eyebrow">{eyebrow}</p>}
        <h1>{title}</h1>
        {lead && <p className="lead">{lead}</p>}
      </div>
    </section>
  )
}

export function SectionHead({ eyebrow, title, lead, action, split = false, center = false }) {
  return (
    <div className={`section-head ${split ? 'section-head--split' : ''} reveal`} style={center ? { textAlign: 'center', justifyItems: 'center' } : undefined}>
      <div>
        {eyebrow && <p className="eyebrow">{eyebrow}</p>}
        <h2>{title}</h2>
      </div>
      {(lead || action) && (
        <div style={{ display: 'grid', gap: 'var(--space-5)', justifyItems: center ? 'center' : 'start' }}>
          {lead && <p className="lead">{lead}</p>}
          {action}
        </div>
      )}
    </div>
  )
}

export function CtaBand({ title = 'Planning a build or renovation?', text = 'Share a few details about your project and we will get in touch to discuss the next steps.' }) {
  const { settings } = useSite()
  const wa = waHref(settings?.whatsAppNumber, 'Hello, I would like to discuss a construction project.')
  return (
    <section className="cta-band on-dark" aria-labelledby="cta-title">
      <div className="hero__grid" aria-hidden="true" />
      <div className="container cta-band__inner">
        <div className="reveal">
          <p className="eyebrow">Start a conversation</p>
          <h2 id="cta-title">{title}</h2>
          <p>{text}</p>
        </div>
        <div className="cta-band__actions reveal reveal-delay-1">
          <Link to="/contact" className="btn btn--gold">Discuss your project <Icon name="arrow" /></Link>
          {wa && (
            <a href={wa} className="btn btn--ghost-light" target="_blank" rel="noopener noreferrer">
              <Icon name="whatsapp" /> WhatsApp
            </a>
          )}
        </div>
      </div>
    </section>
  )
}
