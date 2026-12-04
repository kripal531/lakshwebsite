import Seo from '../../components/ui/Seo'
import { PageHero } from '../../components/ui/Blocks'
import { useSite } from '../site/SiteContext'

export default function PrivacyPage() {
  const { settings } = useSite()
  return (
    <>
      <Seo title="Privacy notice" description="How enquiry information is used." />
      <PageHero eyebrow="Legal" title="Privacy notice" crumbs={[{ label: 'Privacy' }]} />
      <section className="section">
        <div className="container-narrow prose">
          <p>{settings?.privacyPolicy || 'Information you submit through the enquiry form is used only to respond to your enquiry.'}</p>
        </div>
      </section>
    </>
  )
}
