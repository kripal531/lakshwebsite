import { useSearchParams } from 'react-router-dom'
import Seo from '../../components/ui/Seo'
import Icon from '../../components/ui/Icon'
import { PageHero } from '../../components/ui/Blocks'
import { useSite } from '../site/SiteContext'
import { telHref, waHref } from '../../lib/format'
import EnquiryForm from './EnquiryForm'

export default function ContactPage() {
  const { settings, serviceAreas } = useSite()
  const [params] = useSearchParams()
  const tel = telHref(settings?.phone)
  const wa = waHref(settings?.whatsAppNumber, 'Hello, I would like to discuss a construction project.')

  return (
    <>
      <Seo title="Contact & Request an Estimate" description="Discuss your construction or renovation project with Laksh Suthar in Dungarpur, Rajasthan. Request a site visit or estimate." />
      <PageHero eyebrow="Contact" title="Discuss your project" crumbs={[{ label: 'Contact' }]}
        lead="Share a few details and we will get back to you to understand your requirements and plan the next step." />
      <section className="section" id="enquiry">
        <div className="container detail-layout">
          <div>
            <p className="eyebrow">Request an estimate</p>
            <h2 style={{ fontSize: 'var(--step-3)', marginBottom: 'var(--space-6)' }}>Tell us about your project</h2>
            <EnquiryForm defaultType={params.get('type') || ''} />
          </div>
          <aside style={{ display: 'grid', gap: 'var(--space-5)', alignContent: 'start' }}>
            <div className="contact-card on-dark">
              <h3>Get in touch</h3>
              <dl>
                {settings?.phone && <div><dt>Phone</dt><dd><a href={tel}>{settings.phone}</a></dd></div>}
                {settings?.email && <div><dt>Email</dt><dd><a href={`mailto:${settings.email}`}>{settings.email}</a></dd></div>}
                {settings?.address && <div><dt>Address</dt><dd>{settings.address}</dd></div>}
                {settings?.businessHours && <div><dt>Hours</dt><dd>{settings.businessHours}</dd></div>}
                <div><dt>Service area</dt><dd>{(serviceAreas.length ? serviceAreas : ['Dungarpur']).join(', ')}, Rajasthan</dd></div>
                {!settings?.phone && !settings?.email && (
                  <div><dt>Contact details</dt><dd>Please use the enquiry form — direct phone and WhatsApp details will be listed here once confirmed.</dd></div>
                )}
              </dl>
              {(tel || wa) && (
                <div style={{ display: 'flex', flexWrap: 'wrap', gap: 'var(--space-3)' }}>
                  {tel && <a href={tel} className="btn btn--gold btn--sm"><Icon name="phone" /> Call</a>}
                  {wa && <a href={wa} className="btn btn--ghost-light btn--sm" target="_blank" rel="noopener noreferrer"><Icon name="whatsapp" /> WhatsApp</a>}
                </div>
              )}
            </div>
            {settings?.mapEmbedUrl && (
              <iframe className="map-frame" src={settings.mapEmbedUrl} title="Map showing business location" loading="lazy"
                referrerPolicy="no-referrer-when-downgrade" sandbox="allow-scripts allow-same-origin allow-popups" />
            )}
            <p className="field-hint">
              <Icon name="shield" size={16} style={{ verticalAlign: '-3px', marginRight: 6 }} />
              Your details are used only to respond to your enquiry.
            </p>
          </aside>
        </div>
      </section>
    </>
  )
}
