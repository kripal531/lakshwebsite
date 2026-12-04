import { Link, useParams } from 'react-router-dom'
import Seo from '../../components/ui/Seo'
import Icon from '../../components/ui/Icon'
import { CtaBand, PageHero } from '../../components/ui/Blocks'
import { AsyncView, EmptyState } from '../../components/ui/States'
import { useAsync } from '../../hooks/useAsync'
import { useReveal } from '../../hooks/useReveal'
import { publicApi } from '../../lib/publicApi'
import ServiceCard from './ServiceCard'
import NotFoundPage from '../NotFoundPage'

export function ServicesPage() {
  const state = useAsync(() => publicApi.services(), [])
  useReveal(state.loading)
  return (
    <>
      <Seo title="Services" description="Residential, commercial, turnkey construction and renovation services in Dungarpur, Rajasthan." />
      <PageHero eyebrow="Services" title="Construction services" crumbs={[{ label: 'Services' }]}
        lead="Clear scope, careful execution and steady communication — whatever the size of the project." />
      <section className="section">
        <div className="container">
          <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="Services will be listed here soon.">
            {(services) => (
              <div className="grid grid-3">
                {services.map((s, i) => (
                  <div key={s.id} className={`reveal reveal-delay-${i % 3}`}><ServiceCard service={s} index={i} /></div>
                ))}
              </div>
            )}
          </AsyncView>
        </div>
      </section>
      <CtaBand title="Not sure which service fits?" text="Tell us about your plot or property and what you want to achieve. We will help define the right scope." />
    </>
  )
}

export function ServiceDetailPage() {
  const { slug } = useParams()
  const state = useAsync(() => publicApi.service(slug), [slug])
  useReveal(`${slug}-${state.loading}`)

  if (state.error?.status === 404) return <NotFoundPage />
  const s = state.data
  return (
    <>
      {s && <Seo title={s.metaTitle?.replace(/\s*\|.*$/, '') || s.title} description={s.metaDescription || s.shortDescription} image={s.imageUrl} />}
      <PageHero eyebrow="Service" title={s?.title || ' '} lead={s?.shortDescription}
        crumbs={[{ label: 'Services', to: '/services' }, { label: s?.title || '…' }]} />
      <section className="section">
        <div className="container">
          <AsyncView state={state}>
            {(svc) => (
              <div className="detail-layout">
                <div>
                  {svc.imageUrl && (
                    <div className="media-frame ratio-16x9 reveal" style={{ marginBottom: 'var(--space-7)' }}>
                      <img src={svc.imageUrl} alt={svc.title} />
                    </div>
                  )}
                  {svc.overview && (
                    <div className="reveal prose" style={{ marginBottom: 'var(--space-8)' }}>
                      <p className="eyebrow">Overview</p>
                      <p className="lead">{svc.overview}</p>
                    </div>
                  )}
                  {svc.scope.length > 0 && (
                    <div className="reveal" style={{ marginBottom: 'var(--space-8)' }}>
                      <p className="eyebrow">Scope of work</p>
                      <ul className="check-list">{svc.scope.map((x) => <li key={x}>{x}</li>)}</ul>
                    </div>
                  )}
                  {svc.process.length > 0 && (
                    <div className="reveal" style={{ marginBottom: 'var(--space-8)' }}>
                      <p className="eyebrow">Our process</p>
                      <ol className="process-list">{svc.process.map((x) => <li key={x}><span>{x}</span></li>)}</ol>
                    </div>
                  )}
                  {svc.faqs.length > 0 && (
                    <div className="reveal">
                      <p className="eyebrow">Questions</p>
                      {svc.faqs.map((f) => (
                        <details key={f.id} className="faq">
                          <summary>{f.question}<span className="plus" aria-hidden="true" /></summary>
                          <div className="faq__answer">{f.answer}</div>
                        </details>
                      ))}
                    </div>
                  )}
                </div>
                <aside>
                  <div className="facts">
                    {svc.suitableFor.length > 0 ? (
                      <>
                        <p className="eyebrow" style={{ marginBottom: 'var(--space-3)' }}>Suitable for</p>
                        <ul className="check-list">{svc.suitableFor.map((x) => <li key={x}>{x}</li>)}</ul>
                      </>
                    ) : <p className="muted">Every project is different — tell us about yours.</p>}
                    <Link to={`/contact?type=${encodeURIComponent(svc.title)}`} className="btn btn--block">
                      Enquire about this <Icon name="arrow" />
                    </Link>
                  </div>
                </aside>
              </div>
            )}
          </AsyncView>
          {!state.loading && !s && !state.error && <EmptyState title="Service not found" />}
        </div>
      </section>
      <CtaBand />
    </>
  )
}
