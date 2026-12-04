/** Server stores UTC; display in the visitor's local timezone. */
export const formatDateTime = (iso) =>
  iso ? new Date(iso).toLocaleString(undefined, { day: 'numeric', month: 'short', year: 'numeric', hour: '2-digit', minute: '2-digit' }) : '—'

export const formatDate = (iso) =>
  iso ? new Date(iso).toLocaleDateString(undefined, { day: 'numeric', month: 'short', year: 'numeric' }) : '—'

/** DateOnly values ("2026-03-01") — format without timezone shifts. */
export const formatMonthYear = (dateOnly) => {
  if (!dateOnly) return null
  const [y, m] = dateOnly.split('-').map(Number)
  return new Date(y, m - 1, 1).toLocaleDateString(undefined, { month: 'long', year: 'numeric' })
}

export const lines = (text) => (text || '').split('\n').map((s) => s.trim()).filter(Boolean)

export const ENQUIRY_STATUSES = [
  { value: 'New', label: 'New' },
  { value: 'Contacted', label: 'Contacted' },
  { value: 'SiteVisit', label: 'Site Visit' },
  { value: 'EstimateSent', label: 'Estimate Sent' },
  { value: 'Won', label: 'Won' },
  { value: 'Lost', label: 'Lost' },
]
export const enquiryStatusLabel = (v) => ENQUIRY_STATUSES.find((s) => s.value === v)?.label || v

export const PROJECT_STATUSES = ['Draft', 'Ongoing', 'Completed', 'Archived']

export const PROJECT_TYPES = [
  'New Home / Villa',
  'Commercial Building / Shop',
  'Turnkey Construction',
  'Renovation & Remodelling',
  'Extension / Additional Floor',
  'Other',
]

export const BUDGET_RANGES = ['Under ₹10 lakh', '₹10 – 25 lakh', '₹25 – 50 lakh', '₹50 lakh – 1 crore', 'Above ₹1 crore', 'Not sure yet']
export const CONTACT_TIMES = ['Morning (9am – 12pm)', 'Afternoon (12pm – 4pm)', 'Evening (4pm – 7pm)', 'Any time']

/** WhatsApp/phone links are only built from settings the owner has marked verified (server enforces this too). */
export const telHref = (phone) => (phone ? `tel:${phone.replace(/[^\d+]/g, '')}` : null)
export const waHref = (num, text) =>
  num ? `https://wa.me/${num.replace(/\D/g, '')}${text ? `?text=${encodeURIComponent(text)}` : ''}` : null
