import Seo from '../../components/ui/Seo'
import { CtaBand, PageHero } from '../../components/ui/Blocks'
import { ImagePlaceholder } from '../../components/ui/Media'
import { useSite } from '../site/SiteContext'
import { useReveal } from '../../hooks/useReveal'
import { lines } from '../../lib/format'
import { Loading } from '../../components/ui/States'

export default function AboutPage() {
  const { settings, loading } = useSite()
  useReveal(loading)
  const name = settings?.ownerName || settings?.businessName || 'Laksh Suthar'
  const values = lines(settings?.values).map((v) => {
    const [title, ...rest] = v.split(/\s+[—-]\s+/)
    return { title, text: rest.join(' — ') }
  })

  return (
    <>
      <Seo title="About" description={`About ${name} — contractor and builder in Dungarpur, Rajasthan. Our story, philosophy and approach to quality and communication.`} />
      <PageHero eyebrow="About" title={`Meet ${name}`} lead={settings?.tagline} crumbs={[{ label: 'About' }]} />

      {loading ? <Loading /> : (
        <>
          <section className="section">
            <div className="container split">
              <div className="reveal">
                <div className="media-frame ratio-3x4">
                  {settings?.ownerPhotoUrl
                    ? <img src={settings.ownerPhotoUrl} alt={`Portrait of ${name}`} loading="lazy" />
                    : <ImagePlaceholder label="Owner profile photograph to be added" />}
                </div>
              </div>
              <div className="reveal reveal-delay-1">
                <p className="eyebrow">Our story</p>
                <h2 style={{ fontSize: 'var(--step-3)' }}>A builder’s work is measured in the details.</h2>
                <div className="prose">
                  {settings?.aboutStory && <p className="lead">{settings.aboutStory}</p>}
                  {settings?.philosophy && <p>{settings.philosophy}</p>}
                </div>
              </div>
            </div>
          </section>

          {(settings?.mission || values.length > 0) && (
            <section className="section section--stone">
              <div className="container">
                {settings?.mission && (
                  <div className="reveal" style={{ maxWidth: 900, marginBottom: 'var(--space-8)' }}>
                    <p className="eyebrow">Mission</p>
                    <p className="intro-quote">{settings.mission}</p>
                  </div>
                )}
                {values.length > 0 && (
                  <>
                    <p className="eyebrow reveal">Values</p>
                    <div className="grid grid-4">
                      {values.map((v, i) => (
                        <div key={v.title} className={`pillar reveal reveal-delay-${i % 4}`}>
                          <h3>{v.title}</h3>
                          {v.text && <p>{v.text}</p>}
                        </div>
                      ))}
                    </div>
                  </>
                )}
              </div>
            </section>
          )}

          <section className="section">
            <div className="container grid grid-2" style={{ gap: 'var(--space-8)' }}>
              {settings?.qualityStandards && (
                <div className="reveal">
                  <p className="eyebrow">Quality standards</p>
                  <h2 style={{ fontSize: 'var(--step-3)' }}>Checked at every stage</h2>
                  <p className="muted prose">{settings.qualityStandards}</p>
                </div>
              )}
              {settings?.communicationApproach && (
                <div className="reveal reveal-delay-1">
                  <p className="eyebrow">Client communication</p>
                  <h2 style={{ fontSize: 'var(--step-3)' }}>No surprises</h2>
                  <p className="muted prose">{settings.communicationApproach}</p>
                </div>
              )}
            </div>
            {settings?.teamDetails && (
              <div className="container reveal" style={{ marginTop: 'var(--space-8)' }}>
                <p className="eyebrow">The team</p>
                <p className="lead prose">{settings.teamDetails}</p>
              </div>
            )}
          </section>
        </>
      )}
      <CtaBand />
    </>
  )
}
