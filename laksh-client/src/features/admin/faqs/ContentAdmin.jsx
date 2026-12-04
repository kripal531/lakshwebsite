import { useState } from 'react'
import Icon from '../../../components/ui/Icon'
import { AsyncView } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { Field, Modal, Pill, Switch, useConfirm, useFormState, useToast } from '../components/AdminUi'

/* ===================== FAQs ===================== */
const FAQ_EMPTY = { question: '', answer: '', category: '', serviceId: '', displayOrder: 0, isPublished: true }

export function FaqsAdminPage() {
  const toast = useToast()
  const confirm = useConfirm()
  const state = useAsync(() => adminApi.faqs.list(), [])
  const services = useAsync(() => adminApi.services.list(), [])
  const [editing, setEditing] = useState(null)

  const remove = async (f) => {
    if (!(await confirm({ title: 'Delete this FAQ?', message: f.question }))) return
    try { await adminApi.faqs.remove(f.id); toast('FAQ deleted.'); state.reload() } catch (e) { toast(e.message, 'error') }
  }
  const toggle = async (f, v) => {
    try { await adminApi.faqs.update(f.id, { ...f, isPublished: v }); state.reload() } catch (e) { toast(e.message, 'error') }
  }

  return (
    <>
      <div className="page-head">
        <div><h1>FAQs</h1><p>Answers must reflect your real policies. Entries marked “[Owner to confirm]” are drafts.</p></div>
        <button type="button" className="btn" onClick={() => setEditing(FAQ_EMPTY)}><Icon name="plus" /> New FAQ</button>
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="No FAQs yet">
          {(list) => (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th>Question</th><th>Category</th><th>Order</th><th>Visibility</th><th><span className="sr-only">Actions</span></th></tr></thead>
                <tbody>
                  {list.map((f) => (
                    <tr key={f.id}>
                      <td><button type="button" className="link-like" style={{ background: 'none', border: 0, padding: 0, fontWeight: 600, textAlign: 'left', color: 'var(--ink)' }} onClick={() => setEditing(f)}>{f.question}</button>
                        {f.answer.includes('[Owner to confirm') && <> <Pill value="Draft">Needs answer</Pill></>}</td>
                      <td>{f.category || '—'}</td>
                      <td>{f.displayOrder}</td>
                      <td><Switch checked={f.isPublished} label={f.isPublished ? 'Published' : 'Hidden'} onChange={(v) => toggle(f, v)} /></td>
                      <td><div className="actions">
                        <button type="button" className="btn-icon" onClick={() => setEditing(f)} title="Edit"><Icon name="edit" /></button>
                        <button type="button" className="btn-icon danger" onClick={() => remove(f)} title="Delete"><Icon name="trash" /></button>
                      </div></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </AsyncView>
      </div>
      {editing && <FaqModal faq={editing} services={services.data || []} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); state.reload() }} />}
    </>
  )
}

function FaqModal({ faq, services, onClose, onSaved }) {
  const toast = useToast()
  const f = useFormState({ ...FAQ_EMPTY, ...Object.fromEntries(Object.entries(faq).map(([k, v]) => [k, v ?? ''])) })
  const v = f.values
  const save = f.submit(async (vals) => {
    const body = { ...vals, serviceId: vals.serviceId ? Number(vals.serviceId) : null, displayOrder: Number(vals.displayOrder) || 0 }
    if (faq.id) await adminApi.faqs.update(faq.id, body); else await adminApi.faqs.create(body)
    toast('FAQ saved.')
    onSaved()
  }, toast)
  return (
    <Modal title={faq.id ? 'Edit FAQ' : 'New FAQ'} onClose={onClose}>
      <form onSubmit={save} noValidate style={{ display: 'grid', gap: 'var(--space-4)' }}>
        <Field id="q" label="Question" error={f.errors.question}><input id="q" className="input" value={v.question} onChange={f.set('question')} /></Field>
        <Field id="a" label="Answer" error={f.errors.answer}><textarea id="a" className="textarea" rows={5} value={v.answer} onChange={f.set('answer')} /></Field>
        <div className="form-grid">
          <Field id="c" label="Category" optional error={f.errors.category} hint="e.g. Estimates, Payments"><input id="c" className="input" value={v.category} onChange={f.set('category')} /></Field>
          <Field id="o" label="Display order"><input id="o" type="number" className="input" value={v.displayOrder} onChange={f.set('displayOrder')} /></Field>
          <Field id="s" label="Show on service page" optional className="span-2">
            <select id="s" className="select" value={v.serviceId} onChange={f.set('serviceId')}>
              <option value="">— None —</option>
              {services.map((s) => <option key={s.id} value={s.id}>{s.title}</option>)}
            </select>
          </Field>
        </div>
        <Switch checked={v.isPublished} onChange={f.set('isPublished')} label="Published" />
        <div className="modal__actions">
          <button type="button" className="btn btn--outline" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save'}</button>
        </div>
      </form>
    </Modal>
  )
}

/* ===================== Testimonials ===================== */
const T_EMPTY = { customerName: '', quote: '', designation: '', projectReference: '', rating: '', consentConfirmed: false, isPublished: false, displayOrder: 0 }

export function TestimonialsAdminPage() {
  const toast = useToast()
  const confirm = useConfirm()
  const state = useAsync(() => adminApi.testimonials.list(), [])
  const [editing, setEditing] = useState(null)
  const remove = async (t) => {
    if (!(await confirm({ title: 'Delete this testimonial?', message: `From ${t.customerName}` }))) return
    try { await adminApi.testimonials.remove(t.id); toast('Testimonial deleted.'); state.reload() } catch (e) { toast(e.message, 'error') }
  }
  return (
    <>
      <div className="page-head">
        <div><h1>Testimonials</h1><p>Publish only genuine testimonials, with the customer’s permission.</p></div>
        <button type="button" className="btn" onClick={() => setEditing(T_EMPTY)}><Icon name="plus" /> New testimonial</button>
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="No testimonials yet"
          emptyText="When a client agrees to share feedback, add it here. The home page section stays hidden until one is published.">
          {(list) => (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th>Customer</th><th>Quote</th><th>Consent</th><th>Status</th><th><span className="sr-only">Actions</span></th></tr></thead>
                <tbody>
                  {list.map((t) => (
                    <tr key={t.id}>
                      <td><strong>{t.customerName}</strong><br /><small className="muted">{t.designation}</small></td>
                      <td style={{ maxWidth: 420 }}><small>{t.quote.length > 140 ? `${t.quote.slice(0, 140)}…` : t.quote}</small></td>
                      <td>{t.consentConfirmed ? <Pill value="Won">Confirmed</Pill> : <Pill value="Lost">Missing</Pill>}</td>
                      <td>{t.isPublished ? <Pill value="Published" /> : <Pill value="Hidden" />}</td>
                      <td><div className="actions">
                        <button type="button" className="btn-icon" onClick={() => setEditing(t)} title="Edit"><Icon name="edit" /></button>
                        <button type="button" className="btn-icon danger" onClick={() => remove(t)} title="Delete"><Icon name="trash" /></button>
                      </div></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </AsyncView>
      </div>
      {editing && <TestimonialModal item={editing} onClose={() => setEditing(null)} onSaved={() => { setEditing(null); state.reload() }} />}
    </>
  )
}

function TestimonialModal({ item, onClose, onSaved }) {
  const toast = useToast()
  const f = useFormState({ ...T_EMPTY, ...Object.fromEntries(Object.entries(item).map(([k, v]) => [k, v ?? ''])) })
  const v = f.values
  const save = f.submit(async (vals) => {
    const body = { ...vals, rating: vals.rating ? Number(vals.rating) : null, displayOrder: Number(vals.displayOrder) || 0, isPublished: vals.isPublished && vals.consentConfirmed }
    if (item.id) await adminApi.testimonials.update(item.id, body); else await adminApi.testimonials.create(body)
    toast('Testimonial saved.')
    onSaved()
  }, toast)
  return (
    <Modal title={item.id ? 'Edit testimonial' : 'New testimonial'} onClose={onClose}>
      <form onSubmit={save} noValidate style={{ display: 'grid', gap: 'var(--space-4)' }}>
        <Field id="tn" label="Customer display name" error={f.errors.customerName}><input id="tn" className="input" value={v.customerName} onChange={f.set('customerName')} /></Field>
        <Field id="tq" label="Quote" error={f.errors.quote}><textarea id="tq" className="textarea" rows={4} value={v.quote} onChange={f.set('quote')} /></Field>
        <div className="form-grid">
          <Field id="td" label="Designation" optional hint="e.g. Homeowner, Dungarpur"><input id="td" className="input" value={v.designation} onChange={f.set('designation')} /></Field>
          <Field id="tp" label="Project" optional><input id="tp" className="input" value={v.projectReference} onChange={f.set('projectReference')} /></Field>
          <Field id="tr" label="Rating" optional error={f.errors.rating}>
            <select id="tr" className="select" value={v.rating} onChange={f.set('rating')}>
              <option value="">No rating</option>{[5, 4, 3, 2, 1].map((n) => <option key={n} value={n}>{n} / 5</option>)}
            </select>
          </Field>
          <Field id="to" label="Display order"><input id="to" type="number" className="input" value={v.displayOrder} onChange={f.set('displayOrder')} /></Field>
        </div>
        <Switch checked={v.consentConfirmed} onChange={(val) => { f.set('consentConfirmed')(val); if (!val) f.set('isPublished')(false) }}
          label="Customer has given permission to publish this testimonial and their name" />
        <Switch checked={v.isPublished} disabled={!v.consentConfirmed} onChange={f.set('isPublished')} label="Published on website" />
        {f.errors.isPublished && <span className="field-error">{f.errors.isPublished[0]}</span>}
        <div className="modal__actions">
          <button type="button" className="btn btn--outline" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save'}</button>
        </div>
      </form>
    </Modal>
  )
}
