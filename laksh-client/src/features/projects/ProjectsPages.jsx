import { useState } from 'react'
import { Link, useParams, useSearchParams } from 'react-router-dom'
import Seo from '../../components/ui/Seo'
import Icon from '../../components/ui/Icon'
import Lightbox from '../../components/ui/Lightbox'
import { CtaBand, PageHero } from '../../components/ui/Blocks'
import { ImagePlaceholder } from '../../components/ui/Media'
import { AsyncView, EmptyState } from '../../components/ui/States'
import { useAsync } from '../../hooks/useAsync'
import { useReveal } from '../../hooks/useReveal'
import { publicApi } from '../../lib/publicApi'
import { formatMonthYear } from '../../lib/format'
import ProjectCard from './ProjectCard'
import NotFoundPage from '../NotFoundPage'

export function ProjectsPage() {
  const [params, setParams] = useSearchParams()
  const category = params.get('category') || ''
  const page = Number(params.get('page') || 1)
  const categories = useAsync(() => publicApi.projectCategories(), [])
  const state = useAsync(() => publicApi.projects({ category: category || undefined, page, pageSize: 12 }), [category, page])
  useReveal(`${category}-${page}-${state.loading}`)

  const setFilter = (slug) => setParams(slug ? { category: slug } : {})
  const cats = (categories.data || []).filter((c) => c.itemCount > 0)

  return (
    <>
      <Seo title="Projects" description="Residential, commercial and renovation projects by Laksh Suthar in Dungarpur, Rajasthan." />
      <PageHero eyebrow="Portfolio" title="Our projects" crumbs={[{ label: 'Projects' }]}
        lead="Each project is presented with its scope, location and current status." />
      <section className="section">
        <div className="container">
          {cats.length > 0 && (
            <div className="filters" role="group" aria-label="Filter projects by category">
              <button type="button" className="chip" aria-pressed={!category} onClick={() => setFilter('')}>All</button>
              {cats.map((c) => (
                <button key={c.id} type="button" className="chip" aria-pressed={category === c.slug} onClick={() => setFilter(c.slug)}>
                  {c.name} <small>{c.itemCount}</small>
                </button>
              ))}
            </div>
          )}
          <AsyncView state={state} empty={(d) => !d?.items?.length}
            emptyTitle={category ? 'No projects in this category yet.' : 'Projects will be published here soon.'}
            emptyText={category && <button type="button" className="btn btn--outline btn--sm" onClick={() => setFilter('')}>Show all projects</button>}>
            {(data) => (
              <>
                <div className="project-grid" aria-live="polite">
                  {data.items.map((p, i) => (
                    <div key={p.id} className={`reveal reveal-delay-${i % 3}`}><ProjectCard project={p} eager={i < 3} /></div>
                  ))}
                </div>
                {data.totalPages > 1 && (
                  <nav className="pagination" aria-label="Pagination">
                    <button type="button" className="btn btn--outline btn--sm" disabled={page <= 1}
                      onClick={() => setParams({ ...(category && { category }), page: page - 1 })}>Previous</button>
                    <span className="muted">Page {page} of {data.totalPages}</span>
                    <button type="button" className="btn btn--outline btn--sm" disabled={page >= data.totalPages}
                      onClick={() => setParams({ ...(category && { category }), page: page + 1 })}>Next</button>
                  </nav>
                )}
              </>
            )}
          </AsyncView>
        </div>
      </section>
      <CtaBand />
    </>
  )
}

export function ProjectDetailPage() {
  const { slug } = useParams()
  const state = useAsync(() => publicApi.project(slug), [slug])
  const [lightbox, setLightbox] = useState(null)
  useReveal(`${slug}-${state.loading}`)

  if (state.error?.status === 404) return <NotFoundPage />
  const p = state.data
  const facts = p ? [
    ['Category', p.categoryName],
    ['Location', p.location],
    ['Status', p.status],
    ['Area', p.area],
    ['Started', formatMonthYear(p.startDate)],
    ['Completed', formatMonthYear(p.completionDate)],
  ].filter(([, v]) => v) : []

  return (
    <>
      {p && <Seo title={p.metaTitle?.replace(/\s*\|.*$/, '') || p.title} description={p.metaDescription || p.summary} image={p.coverImageUrl} type="article"
        noindex={p.isSample} />}
      <PageHero eyebrow={p?.categoryName || 'Project'} title={p?.title || ' '} lead={p?.summary}
        crumbs={[{ label: 'Projects', to: '/projects' }, { label: p?.title || '…' }]} />
      <section className="section">
        <div className="container">
          <AsyncView state={state}>
            {(proj) => (
              <>
                {proj.isSample && (
                  <div className="notice" role="note">
                    <Icon name="info" />
                    <span><strong>Sample content.</strong> This entry demonstrates the portfolio layout and does not describe a real project. It will be replaced with verified projects before launch.</span>
                  </div>
                )}
                <div className="media-frame ratio-16x9 reveal" style={{ marginBottom: 'var(--space-8)' }}>
                  {proj.coverImageUrl
                    ? <img src={proj.coverImageUrl} alt={`${proj.title} — cover photograph`} fetchPriority="high" />
                    : <ImagePlaceholder label="Project photograph to be added" />}
                </div>
                <div className="detail-layout">
                  <div>
                    {proj.description && (
                      <div className="reveal prose" style={{ marginBottom: 'var(--space-8)' }}>
                        <p className="eyebrow">The project</p>
                        <p className="lead">{proj.description}</p>
                      </div>
                    )}
                    {proj.scope.length > 0 && (
                      <div className="reveal" style={{ marginBottom: 'var(--space-8)' }}>
                        <p className="eyebrow">Scope of work</p>
                        <ul className="check-list">{proj.scope.map((x) => <li key={x}>{x}</li>)}</ul>
                      </div>
                    )}
                    {proj.images.length > 0 && (
                      <div className="reveal">
                        <p className="eyebrow">Photographs</p>
                        <div className="project-gallery">
                          {proj.images.map((img, i) => (
                            <button key={img.id} type="button" onClick={() => setLightbox(i)} aria-label={`Open photo: ${img.altText}`}>
                              <img src={img.thumbnailUrl || img.imageUrl} alt={img.altText} loading="lazy" />
                            </button>
                          ))}
                        </div>
                      </div>
                    )}
                  </div>
                  <aside>
                    <div className="facts">
                      <dl>{facts.map(([k, v]) => <div key={k}><dt>{k}</dt><dd>{v}</dd></div>)}</dl>
                      <Link to="/contact" className="btn btn--block">Discuss a similar project <Icon name="arrow" /></Link>
                    </div>
                  </aside>
                </div>
                {lightbox !== null && (
                  <Lightbox images={proj.images} index={lightbox} onIndex={setLightbox} onClose={() => setLightbox(null)} />
                )}
              </>
            )}
          </AsyncView>
          {!state.loading && !p && !state.error && <EmptyState title="Project not found" />}
          <div style={{ marginTop: 'var(--space-8)' }}>
            <Link to="/projects" className="link-arrow"><Icon name="arrowLeft" /> All projects</Link>
          </div>
        </div>
      </section>
      <CtaBand />
    </>
  )
}
