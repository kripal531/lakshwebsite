import { Link } from 'react-router-dom'
import Seo from '../../components/ui/Seo'
import Icon from '../../components/ui/Icon'
import { CtaBand, HeroArt, SectionHead } from '../../components/ui/Blocks'
import { ImagePlaceholder } from '../../components/ui/Media'
import { Loading } from '../../components/ui/States'
import { useSite } from '../site/SiteContext'
import { useAsync } from '../../hooks/useAsync'
import { useReveal } from '../../hooks/useReveal'
import { publicApi } from '../../lib/publicApi'
import ServiceCard from '../services/ServiceCard'
import ProjectCard from '../projects/ProjectCard'

const COMMITMENTS = [
  { icon: 'compass', title: 'Careful planning', text: 'Scope, sequence and materials are worked out with you before construction begins.' },
  { icon: 'chat', title: 'Transparent communication', text: 'Regular progress updates, and any change in scope or cost is discussed first.' },
  { icon: 'shield', title: 'Safety focus', text: 'A tidy, well-managed site that respects workers, neighbours and the property.' },
  { icon: 'ruler', title: 'Workmanship standards', text: 'Each stage is checked, and finishing details get the same attention as structure.' },
]

const JOURNEY = [
  { title: 'Discuss', text: 'Share your plans, plot details and priorities.' },
  { title: 'Visit & assess', text: 'Understand the site, scope and practical constraints.' },
  { title: 'Plan & estimate', text: 'Agree scope, estimate, milestones and timelines.' },
  { title: 'Build', text: 'Execution with stage-wise updates and quality checks.' },
  { title: 'Handover', text: 'Final walkthrough, finishing touches and handover.' },
]

function headlineMarkup(text) {
  // Italicise the second sentence of the headline for an editorial touch.
  const parts = (text || '').split(/(?<=\.)\s+/)
  if (parts.length < 2) return text
  return <>{parts[0]} <em>{parts.slice(1).join(' ')}</em></>
}

export default function HomePage() {
  const { settings, services, serviceAreas } = useSite()
  const featured = useAsync(() => publicApi.projects({ featured: true, pageSize: 6 }), [])
  const testimonials = useAsync(() => publicApi.testimonials(), [])
  useReveal(`${featured.loading}-${testimonials.loading}-${services.length}`)

  const projects = featured.data?.items || []
  const featuredServices = (services.filter((s) => s.isFeatured).length ? services.filter((s) => s.isFeatured) : services).slice(0, 4)
  const quotes = testimonials.data || []
  const name = settings?.businessName || 'Laksh Suthar'

  const jsonLd = {
    '@context': 'https://schema.org',
    '@type': 'GeneralContractor',
    name,
    description: settings?.defaultMetaDescription,
    areaServed: serviceAreas.length ? serviceAreas : ['Dungarpur'],
    ...(settings?.phone ? { telephone: settings.phone } : {}),
    ...(settings?.email ? { email: settings.email } : {}),
    ...(settings?.address ? { address: { '@type': 'PostalAddress', streetAddress: settings.address, addressRegion: 'Rajasthan', addressCountry: 'IN' } } : {}),
    url: window.location.origin,
  }

  return (
    <>
      <Seo jsonLd={jsonLd} />

      {/* ---------- Hero ---------- */}
      <section className="hero on-dark" aria-labelledby="hero-title">
        {settings?.heroImageUrl ? (
          <div className="hero__media"><img src={settings.heroImageUrl} alt="" fetchPriority="high" /></div>
        ) : (
          <>
            <div className="hero__grid" aria-hidden="true" />
            <div className="hero__art"><HeroArt /></div>
          </>
        )}
        <div className="container">
          <p className="eyebrow">{settings?.tagline || 'Contractor & Builder · Dungarpur, Rajasthan'}</p>
          <h1 id="hero-title">{headlineMarkup(settings?.heroHeadline || 'Building Spaces. Creating Lasting Value.')}</h1>
          <p className="lead">{settings?.heroSubheadline}</p>
          <div className="hero__actions">
            <Link to="/contact" className="btn btn--gold">Discuss your project <Icon name="arrow" /></Link>
            <Link to="/projects" className="btn btn--ghost-light">Explore our work</Link>
          </div>
          <div className="hero__meta" aria-label="What we build">
            <span>Residential</span><span>Commercial</span><span>Turnkey</span><span>Renovation</span>
          </div>
        </div>
      </section>

      {/* ---------- Intro ---------- */}
      <section className="section" aria-labelledby="intro-title">
        <div className="container split">
          <div className="stack-figure reveal">
            <div className="media-frame">
              {settings?.ownerPhotoUrl
                ? <img src={settings.ownerPhotoUrl} alt={`${settings?.ownerName || name}`} loading="lazy" />
                : <ImagePlaceholder label="Owner / site photograph to be added" />}
            </div>
            <div className="stack-figure__accent" aria-hidden="true" />
          </div>
          <div className="reveal reveal-delay-1">
            <p className="eyebrow">About {settings?.ownerName || name}</p>
            <h2 id="intro-title" className="intro-quote">From the first discussion to the <em>finishing details.</em></h2>
            <hr className="rule" />
            <p className="lead">{settings?.introText}</p>
            <Link to="/about" className="link-arrow">Our approach <Icon name="arrow" /></Link>
          </div>
        </div>
      </section>

      {/* ---------- Services ---------- */}
      <section className="section section--stone" aria-labelledby="services-title">
        <div className="container">
          <SectionHead split eyebrow="What we do" title={<span id="services-title">Construction services, planned around you</span>}
            lead="From new homes to commercial spaces and careful renovations — each project is scoped clearly and delivered with attention to detail."
            action={<Link to="/services" className="link-arrow">All services <Icon name="arrow" /></Link>} />
          {services.length === 0 ? <Loading /> : (
            <div className="grid grid-4">
              {featuredServices.map((s, i) => (
                <div key={s.id} className={`reveal reveal-delay-${i % 4}`}><ServiceCard service={s} index={i} /></div>
              ))}
            </div>
          )}
        </div>
      </section>

      {/* ---------- Selected projects ---------- */}
      <section className="section" aria-labelledby="projects-title">
        <div className="container">
          <SectionHead split eyebrow="Selected work" title={<span id="projects-title">Projects</span>}
            lead="A look at the work. Every project is shown with its real scope and status."
            action={<Link to="/projects" className="link-arrow">View all projects <Icon name="arrow" /></Link>} />
          {featured.loading ? <Loading /> : projects.length === 0 ? (
            <p className="muted">Project photographs and case studies will be published here soon.</p>
          ) : (
            <div className="project-grid">
              {projects.slice(0, 3).map((p, i) => (
                <div key={p.id} className={`reveal reveal-delay-${i}`}><ProjectCard project={p} /></div>
              ))}
            </div>
          )}
        </div>
      </section>

      {/* ---------- Commitments ---------- */}
      <section className="section section--dark on-dark" aria-labelledby="why-title">
        <div className="container">
          <SectionHead split eyebrow="Why work with us" title={<span id="why-title">Our commitments on every project</span>}
            lead="These are the standards we hold ourselves to — not slogans, but how the work is run day to day." />
          <div className="grid grid-4">
            {COMMITMENTS.map((c, i) => (
              <div key={c.title} className={`pillar reveal reveal-delay-${i}`}>
                <Icon name={c.icon} className="pillar__icon" />
                <h3>{c.title}</h3>
                <p>{c.text}</p>
              </div>
            ))}
          </div>

          <div style={{ marginTop: 'var(--space-9)' }}>
            <SectionHead eyebrow="How it works" title="A simple construction journey" />
            <ol className="journey">
              {JOURNEY.map((j, i) => (
                <li key={j.title} className={`reveal reveal-delay-${i % 4}`}>
                  <h3>{j.title}</h3>
                  <p>{j.text}</p>
                </li>
              ))}
            </ol>
          </div>
        </div>
      </section>

      {/* ---------- Testimonials (approved only; hidden when none) ---------- */}
      {quotes.length > 0 && (
        <section className="section" aria-labelledby="t-title">
          <div className="container">
            <SectionHead center eyebrow="Client words" title={<span id="t-title">What clients say</span>} />
            <div className="grid grid-3">
              {quotes.slice(0, 3).map((t, i) => (
                <figure key={t.id} className={`testimonial reveal reveal-delay-${i}`}>
                  <blockquote>{t.quote}</blockquote>
                  {t.rating && <span className="stars" aria-label={`${t.rating} out of 5`}>{'★'.repeat(t.rating)}</span>}
                  <figcaption><strong>{t.customerName}</strong>{[t.designation, t.projectReference].filter(Boolean).join(' · ')}</figcaption>
                </figure>
              ))}
            </div>
          </div>
        </section>
      )}

      {/* ---------- Service areas ---------- */}
      <section className={`section-sm ${quotes.length ? 'section--stone' : ''}`} aria-labelledby="areas-title">
        <div className="container split split--wide-left">
          <div className="reveal">
            <p className="eyebrow">Where we work</p>
            <h2 id="areas-title" style={{ fontSize: 'var(--step-3)' }}>Rooted in Dungarpur, Rajasthan</h2>
            <p className="muted">Based in Dungarpur and focused on projects in and around the district. Not sure if we cover your location? Ask us in your enquiry.</p>
          </div>
          <ul className="area-list reveal reveal-delay-1" aria-label="Service areas">
            {(serviceAreas.length ? serviceAreas : ['Dungarpur']).map((a) => <li key={a}>{a}</li>)}
          </ul>
        </div>
      </section>

      <CtaBand />
    </>
  )
}
