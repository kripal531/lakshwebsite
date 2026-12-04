import { useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import Icon from '../../../components/ui/Icon'
import { AsyncView, Loading } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { PROJECT_STATUSES, formatDateTime } from '../../../lib/format'
import { Dropzone, Field, Modal, Pill, Switch, move, useConfirm, useFormState, useToast } from '../components/AdminUi'

/* ===================== List ===================== */
export function ProjectsListPage() {
  const [params, setParams] = useSearchParams()
  const toast = useToast()
  const confirm = useConfirm()
  const [showCats, setShowCats] = useState(false)
  const q = {
    search: params.get('search') || undefined,
    status: params.get('status') || undefined,
    published: params.get('published') || undefined,
    category: params.get('category') || undefined,
    page: Number(params.get('page') || 1),
    pageSize: 20,
    sort: 'updated',
  }
  const key = params.toString()
  const state = useAsync(() => adminApi.projects.list(q), [key])
  const cats = useAsync(() => adminApi.projectCategories.list(), [])

  const update = (patch) => {
    const next = new URLSearchParams(params)
    Object.entries(patch).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    if (!('page' in patch)) next.delete('page')
    setParams(next)
  }

  const act = async (fn, msg) => {
    try { await fn(); toast(msg); state.reload() } catch (e) { toast(e.message, 'error') }
  }
  const remove = async (p) => {
    if (await confirm({ title: `Delete “${p.title}”?`, message: 'The project will be removed from the website. Its record is kept in the database (soft delete).' }))
      act(() => adminApi.projects.remove(p.id), 'Project deleted.')
  }

  return (
    <>
      <div className="page-head">
        <div><h1>Projects</h1><p>Your portfolio. Only published projects appear on the website.</p></div>
        <div className="page-head__actions">
          <button type="button" className="btn btn--outline" onClick={() => setShowCats(true)}>Categories</button>
          <Link to="/admin/projects/new" className="btn"><Icon name="plus" /> New project</Link>
        </div>
      </div>
      <div className="toolbar">
        <label className="sr-only" htmlFor="ps">Search</label>
        <input id="ps" className="input search" placeholder="Search title or location…" defaultValue={q.search}
          onKeyDown={(e) => e.key === 'Enter' && update({ search: e.target.value })} onBlur={(e) => update({ search: e.target.value })} />
        <select className="select" aria-label="Category" value={q.category || ''} onChange={(e) => update({ category: e.target.value })}>
          <option value="">All categories</option>
          {(cats.data || []).map((c) => <option key={c.id} value={c.slug}>{c.name}</option>)}
        </select>
        <select className="select" aria-label="Status" value={q.status || ''} onChange={(e) => update({ status: e.target.value })}>
          <option value="">All statuses</option>
          {PROJECT_STATUSES.map((s) => <option key={s}>{s}</option>)}
        </select>
        <select className="select" aria-label="Visibility" value={q.published || ''} onChange={(e) => update({ published: e.target.value })}>
          <option value="">Published & hidden</option>
          <option value="true">Published</option>
          <option value="false">Hidden</option>
        </select>
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.items?.length} emptyTitle="No projects yet"
          emptyText={<Link to="/admin/projects/new" className="btn btn--sm">Add your first project</Link>}>
          {(d) => (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th></th><th>Project</th><th>Status</th><th>Visibility</th><th>Featured</th><th>Updated</th><th><span className="sr-only">Actions</span></th></tr></thead>
                <tbody>
                  {d.items.map((p) => (
                    <tr key={p.id}>
                      <td>{p.coverThumbnailUrl ? <img className="thumb" src={p.coverThumbnailUrl} alt="" /> : <div className="thumb" />}</td>
                      <td>
                        <Link to={`/admin/projects/${p.id}`}>{p.title}</Link> {p.isSample && <Pill value="Sample">Sample</Pill>}
                        <br /><small className="muted">{p.categoryName}{p.location && ` · ${p.location}`} · {p.imageCount} photo(s)</small>
                      </td>
                      <td>
                        <select className="select" style={{ minHeight: 34, padding: '0.2rem 0.5rem', width: 'auto' }} aria-label={`Status of ${p.title}`}
                          value={p.status} onChange={(e) => act(() => adminApi.projects.status(p.id, e.target.value), 'Status updated.')}>
                          {PROJECT_STATUSES.map((s) => <option key={s}>{s}</option>)}
                        </select>
                      </td>
                      <td><Switch checked={p.isPublished} label={p.isPublished ? 'Published' : 'Hidden'}
                        onChange={(v) => act(() => adminApi.projects.publish(p.id, v), v ? 'Published.' : 'Unpublished.')} /></td>
                      <td><Switch checked={p.isFeatured} label={<span className="sr-only">Featured</span>}
                        onChange={(v) => act(() => adminApi.projects.feature(p.id, v), 'Saved.')} /></td>
                      <td><small>{formatDateTime(p.updatedAt)}</small></td>
                      <td>
                        <div className="actions">
                          {p.isPublished && <a className="btn-icon" href={`/projects/${p.slug}`} target="_blank" rel="noopener noreferrer" title="View on website"><Icon name="eye" /></a>}
                          <Link className="btn-icon" to={`/admin/projects/${p.id}`} title="Edit"><Icon name="edit" /></Link>
                          <button type="button" className="btn-icon danger" onClick={() => remove(p)} title="Delete"><Icon name="trash" /></button>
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
      {showCats && <CategoriesModal api={adminApi.projectCategories} title="Project categories" onClose={() => { setShowCats(false); cats.reload() }} />}
    </>
  )
}

/* ===================== Categories (shared by projects + gallery) ===================== */
export function CategoriesModal({ api, title, onClose }) {
  const toast = useToast()
  const confirm = useConfirm()
  const state = useAsync(() => api.list(), [])
  const [name, setName] = useState('')
  const [editing, setEditing] = useState(null)

  const run = async (fn, msg) => {
    try { await fn(); toast(msg); state.reload() } catch (e) { toast(e.message, 'error') }
  }
  const add = (e) => {
    e.preventDefault()
    if (!name.trim()) return
    run(() => api.create({ name: name.trim(), displayOrder: (state.data?.length || 0) + 1, isActive: true }), 'Category added.')
    setName('')
  }
  return (
    <Modal title={title} onClose={onClose} footer={<button type="button" className="btn" onClick={onClose}>Done</button>}>
      <form onSubmit={add} style={{ display: 'flex', gap: 8, marginBottom: 'var(--space-4)' }}>
        <label className="sr-only" htmlFor="newcat">New category name</label>
        <input id="newcat" className="input" placeholder="New category name" value={name} onChange={(e) => setName(e.target.value)} />
        <button type="submit" className="btn btn--sm" disabled={!name.trim()}>Add</button>
      </form>
      {state.loading && !state.data ? <Loading /> : (
        <table className="table">
          <tbody>
            {(state.data || []).map((c) => (
              <tr key={c.id}>
                <td>
                  {editing?.id === c.id ? (
                    <input className="input" aria-label="Category name" value={editing.name} onChange={(e) => setEditing({ ...editing, name: e.target.value })} />
                  ) : <>{c.name} <small className="muted">({c.itemCount})</small></>}
                </td>
                <td><Switch checked={c.isActive} label={<span className="sr-only">Active</span>}
                  onChange={(v) => run(() => api.update(c.id, { ...c, isActive: v }), 'Saved.')} /></td>
                <td>
                  <div className="actions">
                    {editing?.id === c.id ? (
                      <button type="button" className="btn btn--sm" onClick={() => { run(() => api.update(c.id, { ...c, name: editing.name, slug: '' }), 'Saved.'); setEditing(null) }}>Save</button>
                    ) : (
                      <button type="button" className="btn-icon" onClick={() => setEditing(c)} title="Rename"><Icon name="edit" /></button>
                    )}
                    <button type="button" className="btn-icon danger" title="Delete" onClick={async () => {
                      if (await confirm({ title: `Delete “${c.name}”?`, message: 'This cannot be undone.' })) run(() => api.remove(c.id), 'Category deleted.')
                    }}><Icon name="trash" /></button>
                  </div>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </Modal>
  )
}

/* ===================== Editor ===================== */
const EMPTY = {
  title: '', slug: '', categoryId: '', location: '', summary: '', description: '', scope: '', area: '',
  startDate: '', completionDate: '', status: 'Draft', isFeatured: false, isPublished: false, coverImageUrl: '', metaTitle: '', metaDescription: '',
}

export function ProjectEditPage() {
  const { id } = useParams()
  const isNew = id === 'new'
  const state = useAsync(() => (isNew ? Promise.resolve(null) : adminApi.projects.get(id)), [id])
  const cats = useAsync(() => adminApi.projectCategories.list(), [])
  // Only block on the first load; background reloads (after photo changes) must not remount the form.
  if ((state.data === undefined && !state.error) || (cats.data === undefined && !cats.error)) return <Loading />
  return <ProjectEditor key={id} project={state.data} categories={cats.data || []} error={state.error || cats.error} reload={state.reload} />
}

function ProjectEditor({ project, categories, error, reload }) {
  const navigate = useNavigate()
  const toast = useToast()
  const isNew = !project
  const f = useFormState(project ? {
    ...EMPTY, ...Object.fromEntries(Object.entries(project).map(([k, v]) => [k, v ?? ''])), scope: project.scopeRaw || '',
  } : { ...EMPTY, categoryId: categories[0]?.id || '' })
  const v = f.values

  if (error) return <div className="alert alert--error">{error.message}</div>

  const save = f.submit(async (vals) => {
    const body = {
      ...vals,
      categoryId: Number(vals.categoryId) || 0,
      startDate: vals.startDate || null,
      completionDate: vals.completionDate || null,
      isPublished: vals.isPublished && !['Draft', 'Archived'].includes(vals.status),
    }
    const saved = isNew ? await adminApi.projects.create(body) : await adminApi.projects.update(project.id, body)
    toast(isNew ? 'Project created. You can now add photos.' : 'Project saved.')
    if (isNew) navigate(`/admin/projects/${saved.id}`, { replace: true })
    else reload()
  }, toast)

  const publishBlocked = ['Draft', 'Archived'].includes(v.status)

  return (
    <form onSubmit={save} noValidate>
      <div className="page-head">
        <div>
          <Link to="/admin/projects" className="muted" style={{ textDecoration: 'none' }}>← Projects</Link>
          <h1>{isNew ? 'New project' : v.title || 'Edit project'}</h1>
          {project?.isSample && <p><Pill value="Sample">Sample content</Pill> Replace with a real project before launch.</p>}
        </div>
        <div className="page-head__actions">
          {!isNew && project.isPublished && <a className="btn btn--outline" href={`/projects/${project.slug}`} target="_blank" rel="noopener noreferrer"><Icon name="eye" /> Preview</a>}
          <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save project'}</button>
        </div>
      </div>
      <div className="edit-layout">
        <div>
          <section className="card">
            <div className="form-section">
              <h2>Project details</h2>
              <div className="form-grid">
                <Field id="title" label="Title" error={f.errors.title} className="span-2">
                  <input id="title" className="input" value={v.title} onChange={f.set('title')} />
                </Field>
                <Field id="categoryId" label="Category" error={f.errors.categoryId}>
                  <select id="categoryId" className="select" value={v.categoryId} onChange={f.set('categoryId')}>
                    <option value="">Select…</option>
                    {categories.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                  </select>
                </Field>
                <Field id="location" label="Location" optional error={f.errors.location} hint="Town/area only — never the client’s full address.">
                  <input id="location" className="input" value={v.location} onChange={f.set('location')} />
                </Field>
                <Field id="summary" label="Summary" error={f.errors.summary} hint="One or two sentences shown on project cards." className="span-2">
                  <textarea id="summary" className="textarea" rows={2} style={{ minHeight: 70 }} value={v.summary} onChange={f.set('summary')} maxLength={500} />
                </Field>
                <Field id="description" label="Description" optional error={f.errors.description} className="span-2">
                  <textarea id="description" className="textarea" rows={6} value={v.description} onChange={f.set('description')} />
                </Field>
                <Field id="scope" label="Scope of work" optional error={f.errors.scope} hint="One item per line." className="span-2">
                  <textarea id="scope" className="textarea" rows={4} value={v.scope} onChange={f.set('scope')} />
                </Field>
                <Field id="area" label="Area" optional error={f.errors.area} hint="e.g. 2,400 sq ft">
                  <input id="area" className="input" value={v.area} onChange={f.set('area')} />
                </Field>
                <div />
                <Field id="startDate" label="Start date" optional error={f.errors.startDate}>
                  <input id="startDate" type="date" className="input" value={v.startDate} onChange={f.set('startDate')} />
                </Field>
                <Field id="completionDate" label="Completion date" optional error={f.errors.completionDate}>
                  <input id="completionDate" type="date" className="input" value={v.completionDate} onChange={f.set('completionDate')} />
                </Field>
              </div>
            </div>
          </section>
          {!isNew && <ProjectImages project={project} onChanged={reload} />}
          <section className="card">
            <div className="form-section">
              <h2>SEO</h2>
              <div className="form-grid">
                <Field id="slug" label="URL slug" optional error={f.errors.slug} hint={`/projects/${v.slug || 'generated-from-title'}`}>
                  <input id="slug" className="input" value={v.slug} onChange={f.set('slug')} />
                </Field>
                <Field id="metaTitle" label="Meta title" optional error={f.errors.metaTitle} hint={`${v.metaTitle.length}/70`}>
                  <input id="metaTitle" className="input" value={v.metaTitle} onChange={f.set('metaTitle')} maxLength={70} />
                </Field>
                <Field id="metaDescription" label="Meta description" optional error={f.errors.metaDescription} hint={`${v.metaDescription.length}/170`} className="span-2">
                  <textarea id="metaDescription" className="textarea" style={{ minHeight: 70 }} value={v.metaDescription} onChange={f.set('metaDescription')} maxLength={170} />
                </Field>
              </div>
            </div>
          </section>
        </div>
        <aside className="card" style={{ position: 'sticky', top: 80 }}>
          <div className="form-section">
            <h2>Publishing</h2>
            <Field id="status" label="Status" error={f.errors.status}>
              <select id="status" className="select" value={v.status} onChange={f.set('status')}>
                {PROJECT_STATUSES.map((s) => <option key={s}>{s}</option>)}
              </select>
            </Field>
            <Switch checked={v.isPublished && !publishBlocked} disabled={publishBlocked} onChange={f.set('isPublished')} label="Published on website" />
            {publishBlocked && <span className="field-hint">Set status to Ongoing or Completed to publish.</span>}
            <Switch checked={v.isFeatured} onChange={f.set('isFeatured')} label="Featured on home page" />
            <p className="field-hint">Only publish photos and details the client has permitted.</p>
            <button type="submit" className="btn btn--block" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save project'}</button>
            {!isNew && <small className="muted">Last updated {formatDateTime(project.updatedAt)}</small>}
          </div>
        </aside>
      </div>
    </form>
  )
}

function ProjectImages({ project, onChanged }) {
  const toast = useToast()
  const confirm = useConfirm()
  const [images, setImages] = useState(project.images)
  const [busy, setBusy] = useState(false)
  const [progress, setProgress] = useState(0)
  const [drafts, setDrafts] = useState({})

  const upload = async (files) => {
    setBusy(true)
    setProgress(0)
    try {
      const added = await adminApi.projects.uploadImages(project.id, files, setProgress)
      setImages((s) => [...s, ...added])
      toast(`${added.length} photo(s) uploaded. Please review the alt text.`)
      onChanged()
    } catch (e) { toast(e.message, 'error') } finally { setBusy(false) }
  }
  const reorder = async (index, delta) => {
    const next = move(images, index, delta)
    setImages(next)
    try { await adminApi.projects.reorderImages(project.id, next.map((i) => i.id)) } catch (e) { toast(e.message, 'error') }
  }
  const saveMeta = async (img) => {
    const d = drafts[img.id]
    if (!d) return
    try {
      const saved = await adminApi.projects.updateImage(project.id, img.id, { altText: d.altText ?? img.altText, caption: d.caption ?? img.caption })
      setImages((s) => s.map((x) => (x.id === img.id ? saved : x)))
      setDrafts(({ [img.id]: _, ...rest }) => rest)
      toast('Photo details saved.')
    } catch (e) { toast(e.message, 'error') }
  }
  const remove = async (img) => {
    if (!(await confirm({ title: 'Delete this photo?', message: 'The image file will be permanently removed.' }))) return
    try {
      await adminApi.projects.deleteImage(project.id, img.id)
      setImages((s) => s.filter((x) => x.id !== img.id))
      toast('Photo deleted.')
      onChanged()
    } catch (e) { toast(e.message, 'error') }
  }
  const setCover = async (img) => {
    try { await adminApi.projects.setCover(project.id, img.id); toast('Cover image set.'); onChanged() } catch (e) { toast(e.message, 'error') }
  }
  const draft = (id, k, val) => setDrafts((s) => ({ ...s, [id]: { ...s[id], [k]: val } }))

  return (
    <section className="card">
      <div className="card__head"><h2>Photos ({images.length})</h2></div>
      <Dropzone onFiles={upload} busy={busy} progress={progress} />
      {images.length > 0 && (
        <div className="image-grid" style={{ marginTop: 'var(--space-5)' }}>
          {images.map((img, i) => (
            <div key={img.id} className="image-tile">
              <div className="image-tile__img">
                <img src={img.thumbnailUrl || img.imageUrl} alt={img.altText} />
                {(project.coverImageUrl === img.imageUrl || (!project.coverImageUrl && i === 0)) && <span className="pill pill--Published">Cover</span>}
              </div>
              <div className="image-tile__body">
                <label className="sr-only" htmlFor={`alt-${img.id}`}>Alt text</label>
                <input id={`alt-${img.id}`} className="input" placeholder="Alt text (describe the photo)" value={drafts[img.id]?.altText ?? img.altText}
                  onChange={(e) => draft(img.id, 'altText', e.target.value)} onBlur={() => saveMeta(img)} />
                <label className="sr-only" htmlFor={`cap-${img.id}`}>Caption</label>
                <input id={`cap-${img.id}`} className="input" placeholder="Caption (optional)" value={drafts[img.id]?.caption ?? img.caption ?? ''}
                  onChange={(e) => draft(img.id, 'caption', e.target.value)} onBlur={() => saveMeta(img)} />
              </div>
              <div className="image-tile__actions">
                <button type="button" className="btn-icon" onClick={() => reorder(i, -1)} disabled={i === 0} title="Move earlier"><Icon name="chevronLeft" /></button>
                <button type="button" className="btn-icon" onClick={() => reorder(i, 1)} disabled={i === images.length - 1} title="Move later"><Icon name="chevronRight" /></button>
                <button type="button" className="btn btn--outline btn--sm" onClick={() => setCover(img)}>Set cover</button>
                <button type="button" className="btn-icon danger" style={{ marginLeft: 'auto' }} onClick={() => remove(img)} title="Delete photo"><Icon name="trash" /></button>
              </div>
            </div>
          ))}
        </div>
      )}
    </section>
  )
}
