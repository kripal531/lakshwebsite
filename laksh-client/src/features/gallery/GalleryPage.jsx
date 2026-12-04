import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import Seo from '../../components/ui/Seo'
import Lightbox from '../../components/ui/Lightbox'
import { CtaBand, PageHero } from '../../components/ui/Blocks'
import { AsyncView } from '../../components/ui/States'
import { useAsync } from '../../hooks/useAsync'
import { useReveal } from '../../hooks/useReveal'
import { publicApi } from '../../lib/publicApi'

export default function GalleryPage() {
  const [params, setParams] = useSearchParams()
  const category = params.get('category') || ''
  const categories = useAsync(() => publicApi.galleryCategories(), [])
  const state = useAsync(() => publicApi.gallery(category || undefined), [category])
  const [index, setIndex] = useState(null)
  useReveal(`${category}-${state.loading}`)
  const cats = (categories.data || []).filter((c) => c.itemCount > 0)

  return (
    <>
      <Seo title="Gallery" description="Photographs of construction, interiors, exteriors and finishing work by Laksh Suthar, Dungarpur." />
      <PageHero eyebrow="Gallery" title="Spaces & details" crumbs={[{ label: 'Gallery' }]}
        lead="Exteriors, interiors, site progress and the finishing details that make a building feel complete." />
      <section className="section">
        <div className="container">
          {cats.length > 0 && (
            <div className="filters" role="group" aria-label="Filter gallery by category">
              <button type="button" className="chip" aria-pressed={!category} onClick={() => setParams({})}>All</button>
              {cats.map((c) => (
                <button key={c.id} type="button" className="chip" aria-pressed={category === c.slug} onClick={() => setParams({ category: c.slug })}>
                  {c.name} <small>{c.itemCount}</small>
                </button>
              ))}
            </div>
          )}
          <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="Photographs will be added soon."
            emptyText={<p>Project photographs are published once they are ready and approved.</p>}>
            {(images) => (
              <>
                <div className="masonry">
                  {images.map((img, i) => (
                    <figure key={img.id} className="reveal">
                      <button type="button" onClick={() => setIndex(i)} aria-label={`Open photo: ${img.altText}`}>
                        <img src={img.thumbnailUrl || img.imageUrl} alt={img.altText} loading={i < 6 ? 'eager' : 'lazy'} decoding="async" />
                      </button>
                      {img.caption && <figcaption>{img.caption}</figcaption>}
                    </figure>
                  ))}
                </div>
                {index !== null && <Lightbox images={images} index={index} onIndex={setIndex} onClose={() => setIndex(null)} />}
              </>
            )}
          </AsyncView>
        </div>
      </section>
      <CtaBand />
    </>
  )
}
