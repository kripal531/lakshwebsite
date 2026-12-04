import { Link, useNavigate, useParams } from 'react-router-dom'
import Icon from '../../../components/ui/Icon'
import { AsyncView, Loading } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { Field, ImageUploadField, Pill, Switch, move, useConfirm, useFormState, useToast } from '../components/AdminUi'

const ICONS = ['home', 'building', 'key', 'renovate', 'structure', 'finish', 'layers', 'compass', 'ruler', 'shield']

export function ServicesListPage() {
  const toast = useToast()
  const confirm = useConfirm()
  const state = useAsync(() => adminApi.services.list(), [])

  const reorder = async (i, d) => {
    const next = move(state.data, i, d)
    state.setData(next)
    try { await adminApi.services.reorder(next.map((s) => s.id)) } catch (e) { toast(e.message, 'error'); state.reload() }
  }
  const togglePublish = async (s, v) => {
    try {
      await adminApi.services.update(s.id, { ...s, scope: s.scope.join('\n'), process: s.process.join('\n'), suitableFor: s.suitableFor.join('\n'), isPublished: v })
      toast(v ? 'Service published.' : 'Service hidden.')
      state.reload()
    } catch (e) { toast(e.message, 'error') }
  }
  const remove = async (s) => {
    if (!(await confirm({ title: `Delete “${s.title}”?`, message: 'This permanently removes the service. Consider hiding it instead.' }))) return
    try { await adminApi.services.remove(s.id); toast('Service deleted.'); state.reload() } catch (e) { toast(e.message, 'error') }
  }

  return (
    <>
      <div className="page-head">
        <div><h1>Services</h1><p>Only publish services you actually offer. Use the arrows to set the display order.</p></div>
        <Link to="/admin/services/new" className="btn"><Icon name="plus" /> New service</Link>
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="No services yet">
          {(list) => (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th>Order</th><th>Service</th><th>Visibility</th><th><span className="sr-only">Actions</span></th></tr></thead>
                <tbody>
                  {list.map((s, i) => (
                    <tr key={s.id}>
                      <td>
                        <div className="actions" style={{ justifyContent: 'flex-start' }}>
                          <button type="button" className="btn-icon" disabled={i === 0} onClick={() => reorder(i, -1)} title="Move up"><Icon name="chevronUp" /></button>
                          <button type="button" className="btn-icon" disabled={i === list.length - 1} onClick={() => reorder(i, 1)} title="Move down"><Icon name="chevronDown" /></button>
                        </div>
                      </td>
                      <td>
                        <Link to={`/admin/services/${s.id}`}>{s.title}</Link> {s.isFeatured && <Pill value="Published">Featured</Pill>}
                        <br /><small className="muted">{s.shortDescription}</small>
                      </td>
                      <td><Switch checked={s.isPublished} label={s.isPublished ? 'Published' : 'Hidden'} onChange={(v) => togglePublish(s, v)} /></td>
                      <td>
                        <div className="actions">
                          <Link className="btn-icon" to={`/admin/services/${s.id}`} title="Edit"><Icon name="edit" /></Link>
                          <button type="button" className="btn-icon danger" onClick={() => remove(s)} title="Delete"><Icon name="trash" /></button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </AsyncView>
      </div>
    </>
  )
}

const EMPTY = { title: '', slug: '', shortDescription: '', overview: '', scope: '', process: '', suitableFor: '', imageUrl: '', icon: 'home', displayOrder: 0, isPublished: true, isFeatured: false, metaTitle: '', metaDescription: '' }

export function ServiceEditPage() {
  const { id } = useParams()
  const isNew = id === 'new'
  const state = useAsync(() => (isNew ? Promise.resolve(null) : adminApi.services.get(id)), [id])
  if (state.loading && state.data === undefined) return <Loading />
  if (state.error) return <div className="alert alert--error">{state.error.message}</div>
  return <ServiceEditor key={id} service={state.data} />
}

function ServiceEditor({ service }) {
  const navigate = useNavigate()
  const toast = useToast()
  const isNew = !service
  const f = useFormState(service ? {
    ...EMPTY, ...Object.fromEntries(Object.entries(service).map(([k, v]) => [k, v ?? ''])),
    scope: service.scope.join('\n'), process: service.process.join('\n'), suitableFor: service.suitableFor.join('\n'),
  } : EMPTY)
  const v = f.values

  const save = f.submit(async (vals) => {
    const body = { ...vals, displayOrder: Number(vals.displayOrder) || 0 }
    const saved = isNew ? await adminApi.services.create(body) : await adminApi.services.update(service.id, body)
    toast('Service saved.')
    if (isNew) navigate(`/admin/services/${saved.id}`, { replace: true })
  }, toast)

  return (
    <form onSubmit={save} noValidate>
      <div className="page-head">
        <div>
          <Link to="/admin/services" className="muted" style={{ textDecoration: 'none' }}>← Services</Link>
          <h1>{isNew ? 'New service' : v.title}</h1>
        </div>
        <div className="page-head__actions">
          {!isNew && service.isPublished && <a className="btn btn--outline" href={`/services/${service.slug}`} target="_blank" rel="noopener noreferrer"><Icon name="eye" /> Preview</a>}
          <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save service'}</button>
        </div>
      </div>
      <div className="edit-layout">
        <section className="card">
          <div className="form-grid">
            <Field id="title" label="Title" error={f.errors.title} className="span-2"><input id="title" className="input" value={v.title} onChange={f.set('title')} /></Field>
            <Field id="shortDescription" label="Short description" error={f.errors.shortDescription} className="span-2" hint="Shown on service cards.">
              <textarea id="shortDescription" className="textarea" style={{ minHeight: 70 }} value={v.shortDescription} onChange={f.set('shortDescription')} maxLength={400} />
            </Field>
            <Field id="overview" label="Overview" optional error={f.errors.overview} className="span-2">
              <textarea id="overview" className="textarea" rows={5} value={v.overview} onChange={f.set('overview')} />
            </Field>
            <Field id="scope" label="Scope" optional hint="One item per line." error={f.errors.scope}>
              <textarea id="scope" className="textarea" rows={5} value={v.scope} onChange={f.set('scope')} />
            </Field>
            <Field id="process" label="Process steps" optional hint="One step per line." error={f.errors.process}>
              <textarea id="process" className="textarea" rows={5} value={v.process} onChange={f.set('process')} />
            </Field>
            <Field id="suitableFor" label="Suitable for" optional hint="One per line." error={f.errors.suitableFor} className="span-2">
              <textarea id="suitableFor" className="textarea" rows={3} value={v.suitableFor} onChange={f.set('suitableFor')} />
            </Field>
            <div className="span-2"><ImageUploadField label="Service image (optional)" value={v.imageUrl} onChange={f.set('imageUrl')} folder="services" /></div>
            <Field id="slug" label="URL slug" optional error={f.errors.slug} hint={`/services/${v.slug || 'generated-from-title'}`}><input id="slug" className="input" value={v.slug} onChange={f.set('slug')} /></Field>
            <Field id="metaTitle" label="Meta title" optional error={f.errors.metaTitle} hint={`${v.metaTitle.length}/70`}><input id="metaTitle" className="input" value={v.metaTitle} onChange={f.set('metaTitle')} maxLength={70} /></Field>
            <Field id="metaDescription" label="Meta description" optional error={f.errors.metaDescription} hint={`${v.metaDescription.length}/170`} className="span-2">
              <textarea id="metaDescription" className="textarea" style={{ minHeight: 70 }} value={v.metaDescription} onChange={f.set('metaDescription')} maxLength={170} />
            </Field>
          </div>
        </section>
        <aside className="card">
          <div className="form-section">
            <h2>Display</h2>
            <Switch checked={v.isPublished} onChange={f.set('isPublished')} label="Published" />
            <Switch checked={v.isFeatured} onChange={f.set('isFeatured')} label="Featured on home page" />
            <Field id="icon" label="Icon">
              <div style={{ display: 'flex', flexWrap: 'wrap', gap: 6 }} role="radiogroup" aria-label="Icon">
                {ICONS.map((ic) => (
                  <button key={ic} type="button" role="radio" aria-checked={v.icon === ic} className="btn-icon" title={ic}
                    style={v.icon === ic ? { borderColor: 'var(--ink)', background: 'var(--limestone)' } : undefined} onClick={() => f.set('icon')(ic)}>
                    <Icon name={ic} />
                  </button>
                ))}
              </div>
            </Field>
            <p className="field-hint">Service FAQs can be linked from the FAQs page.</p>
          </div>
        </aside>
      </div>
    </form>
  )
}
