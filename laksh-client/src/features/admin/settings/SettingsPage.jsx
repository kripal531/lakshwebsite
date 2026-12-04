import { useState } from 'react'
import { Loading } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { useSite } from '../../site/SiteContext'
import { useAuth } from '../auth/AuthContext'
import { Field, ImageUploadField, Switch, useFormState, useToast } from '../components/AdminUi'

const TABS = ['Business & contact', 'Home page', 'About page', 'Social & SEO', 'Legal']

export default function SettingsPage() {
  const state = useAsync(() => adminApi.settings.get(), [])
  if (state.loading && !state.data) return <Loading />
  if (state.error) return <div className="alert alert--error">{state.error.message}</div>
  return <SettingsForm initial={state.data} />
}

function SettingsForm({ initial }) {
  const toast = useToast()
  const { isAdmin } = useAuth()
  const site = useSite()
  const [tab, setTab] = useState(0)
  const f = useFormState(Object.fromEntries(Object.entries(initial).map(([k, v]) => [k, v ?? ''])))
  const v = f.values

  const save = f.submit(async (vals) => {
    await adminApi.settings.update(vals)
    toast('Settings saved.')
    site.reload()
  }, toast)

  const text = (key, label, opts = {}) => (
    <Field id={key} label={label} optional={opts.optional !== false} error={f.errors[key]} hint={opts.hint} className={opts.wide ? 'span-2' : ''}>
      {opts.rows ? (
        <textarea id={key} className="textarea" rows={opts.rows} value={v[key]} onChange={f.set(key)} maxLength={opts.max} />
      ) : (
        <input id={key} className="input" type={opts.type || 'text'} value={v[key]} onChange={f.set(key)} maxLength={opts.max} />
      )}
    </Field>
  )

  return (
    <form onSubmit={save} noValidate>
      <div className="page-head">
        <div><h1>Website settings</h1><p>Business details and editable page content.</p></div>
        {isAdmin && <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save settings'}</button>}
      </div>
      {!isAdmin && <div className="alert alert--info" style={{ marginBottom: 'var(--space-5)' }}>Only administrators can change website settings.</div>}
      {Object.keys(f.errors).length > 0 && <div className="alert alert--error" role="alert" style={{ marginBottom: 'var(--space-5)' }}>Some fields need attention: {Object.keys(f.errors).join(', ')}.</div>}
      <div className="tabs" role="tablist">
        {TABS.map((t, i) => <button key={t} type="button" role="tab" aria-selected={tab === i} onClick={() => setTab(i)}>{t}</button>)}
      </div>
      <fieldset disabled={!isAdmin} style={{ border: 0, padding: 0, margin: 0 }}>
        <section className="card" hidden={tab !== 0}>
          <div className="form-grid">
            {text('businessName', 'Business name', { optional: false })}
            {text('tagline', 'Tagline')}
            <div className="span-2"><ImageUploadField label="Logo (optional)" value={v.logoUrl} onChange={f.set('logoUrl')} folder="settings" hint="A square or horizontal logo on a transparent or light background works best." /></div>
            {text('phone', 'Phone number', { hint: 'e.g. +91 98xxxxxxx' })}
            {text('whatsAppNumber', 'WhatsApp number', { hint: 'Digits only with country code, e.g. 9198xxxxxxxx' })}
            {text('email', 'Email', { type: 'email' })}
            {text('businessHours', 'Business hours', { rows: 2, hint: 'e.g. Mon–Sat, 9am – 7pm' })}
            <div className="span-2">
              <Switch checked={v.contactDetailsVerified} onChange={f.set('contactDetailsVerified')}
                label="Phone, WhatsApp and email are verified — show them publicly (enables click-to-call and WhatsApp buttons)" />
            </div>
            {text('address', 'Business address', { rows: 2, wide: true })}
            {text('mapEmbedUrl', 'Google Maps embed URL', { wide: true, hint: 'Google Maps → Share → Embed a map → copy only the src="https://www.google.com/maps/embed?..." URL.' })}
            <div className="span-2">
              <Switch checked={v.addressVerified} onChange={f.set('addressVerified')} label="Address is confirmed — show the address and map publicly" />
            </div>
            {text('serviceAreas', 'Service areas', { rows: 4, wide: true, hint: 'One location per line. List only areas you actually serve.' })}
          </div>
        </section>

        <section className="card" hidden={tab !== 1}>
          <div className="form-grid">
            {text('heroHeadline', 'Hero headline', { wide: true })}
            {text('heroSubheadline', 'Hero supporting line', { rows: 2, wide: true })}
            <div className="span-2"><ImageUploadField label="Hero background photo (optional)" value={v.heroImageUrl} onChange={f.set('heroImageUrl')} folder="settings" hint="Landscape, at least 2000px wide. Without a photo, an architectural line illustration is shown." /></div>
            {text('introText', 'Introduction', { rows: 4, wide: true })}
          </div>
        </section>

        <section className="card" hidden={tab !== 2}>
          <div className="form-grid">
            {text('ownerName', 'Owner name')}
            <div />
            <div className="span-2"><ImageUploadField label="Owner profile photo" value={v.ownerPhotoUrl} onChange={f.set('ownerPhotoUrl')} folder="about" /></div>
            {text('aboutStory', 'Business story', { rows: 5, wide: true })}
            {text('philosophy', 'Working philosophy', { rows: 4, wide: true })}
            {text('mission', 'Mission', { rows: 2, wide: true })}
            {text('values', 'Values', { rows: 5, wide: true, hint: 'One per line. Format: Title — description' })}
            {text('qualityStandards', 'Quality standards', { rows: 3, wide: true })}
            {text('communicationApproach', 'Client communication approach', { rows: 3, wide: true })}
            {text('teamDetails', 'Team details', { rows: 3, wide: true })}
          </div>
        </section>

        <section className="card" hidden={tab !== 3}>
          <div className="form-grid">
            {text('facebookUrl', 'Facebook URL')}
            {text('instagramUrl', 'Instagram URL')}
            {text('youTubeUrl', 'YouTube URL')}
            {text('linkedInUrl', 'LinkedIn URL')}
            {text('footerText', 'Footer text', { rows: 2, wide: true })}
            {text('defaultMetaTitle', 'Default page title (SEO)', { max: 70, wide: true, hint: `${v.defaultMetaTitle.length}/70` })}
            {text('defaultMetaDescription', 'Default meta description (SEO)', { rows: 2, max: 170, wide: true, hint: `${v.defaultMetaDescription.length}/170` })}
          </div>
        </section>

        <section className="card" hidden={tab !== 4}>
          {text('privacyPolicy', 'Privacy notice', { rows: 12, wide: true, hint: 'Shown on /privacy and linked from the enquiry form consent text.' })}
        </section>
      </fieldset>
    </form>
  )
}
