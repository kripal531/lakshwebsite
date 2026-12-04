import { useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import Icon from '../../components/ui/Icon'
import { publicApi } from '../../lib/publicApi'
import { BUDGET_RANGES, CONTACT_TIMES, PROJECT_TYPES } from '../../lib/format'

/** Mirrors the server-side FluentValidation rules so users get instant feedback. */
const schema = z.object({
  name: z.string().trim().min(1, 'Please enter your name.').max(150),
  phone: z.string().trim().min(1, 'Please enter your phone number.').regex(/^[+]?[0-9\s\-()]{7,20}$/, 'Please enter a valid phone number.'),
  email: z.union([z.literal(''), z.string().trim().email('Please enter a valid email address.')]).optional(),
  projectType: z.string().min(1, 'Please select a project type.'),
  projectLocation: z.string().trim().min(1, 'Please enter the project location.').max(200),
  approxArea: z.string().max(100).optional(),
  budgetRange: z.string().optional(),
  preferredContactTime: z.string().optional(),
  description: z.string().trim().min(10, 'Please add a little more detail (at least 10 characters).').max(4000),
  consent: z.literal(true, { error: 'Please confirm consent so we can contact you.' }),
  website: z.string().optional(),
})

function Field({ id, label, optional, error, hint, children }) {
  return (
    <div className="field">
      <label htmlFor={id}>{label}{optional && <span className="optional">(optional)</span>}</label>
      {children}
      {hint && !error && <span className="field-hint" id={`${id}-hint`}>{hint}</span>}
      {error && <span className="field-error" id={`${id}-error`} role="alert"><Icon name="alert" size={14} />{error.message}</span>}
    </div>
  )
}

export default function EnquiryForm({ defaultType = '' }) {
  const startedAt = useRef(Date.now())
  const [result, setResult] = useState(null)
  const [serverError, setServerError] = useState(null)
  const types = defaultType && !PROJECT_TYPES.includes(defaultType) ? [defaultType, ...PROJECT_TYPES] : PROJECT_TYPES

  const { register, handleSubmit, setError, reset, formState: { errors, isSubmitting } } = useForm({
    resolver: zodResolver(schema),
    defaultValues: { projectType: defaultType, email: '', consent: false, website: '' },
    mode: 'onTouched',
  })

  const a11y = (name) => ({
    'aria-invalid': errors[name] ? 'true' : 'false',
    'aria-describedby': errors[name] ? `${name}-error` : undefined,
  })

  const onSubmit = async (values) => {
    setServerError(null)
    try {
      const res = await publicApi.submitEnquiry({ ...values, elapsedMs: Date.now() - startedAt.current })
      setResult(res.message)
      reset()
      window.scrollTo({ top: document.getElementById('enquiry')?.offsetTop - 100, behavior: 'smooth' })
    } catch (err) {
      if (err.errors) {
        Object.entries(err.errors).forEach(([k, msgs]) => setError(k, { message: msgs[0] }))
      }
      setServerError(err.message)
    }
  }

  if (result) {
    return (
      <div className="success-panel" role="status">
        <Icon name="checkCircle" />
        <h3>Thank you — your enquiry has been received.</h3>
        <p className="muted">{result}</p>
        <button type="button" className="btn btn--outline btn--sm" onClick={() => { setResult(null); startedAt.current = Date.now() }}>
          Send another enquiry
        </button>
      </div>
    )
  }

  return (
    <form onSubmit={handleSubmit(onSubmit)} noValidate aria-describedby={serverError ? 'form-error' : undefined}>
      {serverError && <div className="alert alert--error" id="form-error" role="alert" style={{ marginBottom: 'var(--space-5)' }}>{serverError}</div>}
      <div className="form-grid">
        <Field id="name" label="Your name" error={errors.name}>
          <input id="name" className="input" autoComplete="name" {...register('name')} {...a11y('name')} />
        </Field>
        <Field id="phone" label="Phone number" error={errors.phone}>
          <input id="phone" className="input" type="tel" inputMode="tel" autoComplete="tel" {...register('phone')} {...a11y('phone')} />
        </Field>
        <Field id="email" label="Email" optional error={errors.email}>
          <input id="email" className="input" type="email" autoComplete="email" {...register('email')} {...a11y('email')} />
        </Field>
        <Field id="projectType" label="Project type" error={errors.projectType}>
          <select id="projectType" className="select" {...register('projectType')} {...a11y('projectType')}>
            <option value="">Select…</option>
            {types.map((t) => <option key={t}>{t}</option>)}
          </select>
        </Field>
        <Field id="projectLocation" label="Project location" error={errors.projectLocation} hint="Town / area, e.g. Dungarpur">
          <input id="projectLocation" className="input" {...register('projectLocation')} {...a11y('projectLocation')} />
        </Field>
        <Field id="approxArea" label="Approx. plot / built-up area" optional error={errors.approxArea} hint="e.g. 1,500 sq ft">
          <input id="approxArea" className="input" {...register('approxArea')} />
        </Field>
        <Field id="budgetRange" label="Expected budget" optional>
          <select id="budgetRange" className="select" {...register('budgetRange')}>
            <option value="">Prefer not to say</option>
            {BUDGET_RANGES.map((b) => <option key={b}>{b}</option>)}
          </select>
        </Field>
        <Field id="preferredContactTime" label="Preferred contact time" optional>
          <select id="preferredContactTime" className="select" {...register('preferredContactTime')}>
            <option value="">Any time</option>
            {CONTACT_TIMES.map((b) => <option key={b}>{b}</option>)}
          </select>
        </Field>
        <div className="span-2">
          <Field id="description" label="Tell us about your project" error={errors.description}>
            <textarea id="description" className="textarea" rows={6} {...register('description')} {...a11y('description')}
              placeholder="What would you like to build or renovate? Any timelines or priorities?" />
          </Field>
        </div>

        {/* Honeypot — hidden from people and assistive tech, bots fill it in. */}
        <div className="hp-field" aria-hidden="true">
          <label htmlFor="website">Website</label>
          <input id="website" tabIndex={-1} autoComplete="off" {...register('website')} />
        </div>

        <div className="span-2 field">
          <label className="checkbox" htmlFor="consent" style={{ textTransform: 'none', letterSpacing: 0, fontWeight: 400 }}>
            <input id="consent" type="checkbox" {...register('consent')} {...a11y('consent')} />
            <span>I agree that the details above may be used to contact me about my enquiry. They will not be shared for marketing. See the <Link to="/privacy">privacy notice</Link>.</span>
          </label>
          {errors.consent && <span className="field-error" id="consent-error" role="alert"><Icon name="alert" size={14} />{errors.consent.message}</span>}
        </div>
        <div className="span-2">
          <button type="submit" className="btn" disabled={isSubmitting}>
            {isSubmitting ? 'Sending…' : <>Send enquiry <Icon name="arrow" /></>}
          </button>
        </div>
      </div>
    </form>
  )
}
