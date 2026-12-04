import { useState } from 'react'
import Icon from '../../../components/ui/Icon'
import { AsyncView } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { Dropzone, Pill, Switch, move, useConfirm, useToast } from '../components/AdminUi'
import { CategoriesModal } from '../projects/ProjectsAdmin'

export default function GalleryAdminPage() {
  const toast = useToast()
  const confirm = useConfirm()
  const [filter, setFilter] = useState('')
  const [uploadCat, setUploadCat] = useState('')
  const [busy, setBusy] = useState(false)
  const [progress, setProgress] = useState(0)
  const [showCats, setShowCats] = useState(false)
  const cats = useAsync(() => adminApi.gallery.categories.list(), [])
  const state = useAsync(() => adminApi.gallery.list(filter || undefined), [filter])
  const [drafts, setDrafts] = useState({})

  const upload = async (files) => {
    setBusy(true)
    setProgress(0)
    try {
      const added = await adminApi.gallery.upload(files, uploadCat || undefined, setProgress)
      toast(`${added.length} image(s) uploaded. Please add descriptive alt text.`)
      state.reload()
      cats.reload()
    } catch (e) { toast(e.message, 'error') } finally { setBusy(false) }
  }

  const save = async (img, patch = {}) => {
    const d = { ...drafts[img.id], ...patch }
    const body = { categoryId: img.categoryId, altText: img.altText, caption: img.caption, isPublished: img.isPublished, ...d }
    if (body.categoryId === '') body.categoryId = null
    try {
      const saved = await adminApi.gallery.update(img.id, body)
      state.setData((list) => list.map((x) => (x.id === img.id ? saved : x)))
      setDrafts(({ [img.id]: _, ...rest }) => rest)
      if (Object.keys(patch).length) toast('Saved.')
    } catch (e) { toast(e.message, 'error') }
  }
  const draft = (id, k, v) => setDrafts((s) => ({ ...s, [id]: { ...s[id], [k]: v } }))

  const reorder = async (i, d) => {
    const next = move(state.data, i, d)
    state.setData(next)
    try { await adminApi.gallery.reorder(next.map((x) => x.id)) } catch (e) { toast(e.message, 'error') }
  }
  const remove = async (img) => {
    if (!(await confirm({ title: 'Delete this image?', message: 'The image file will be permanently removed.' }))) return
    try { await adminApi.gallery.remove(img.id); toast('Image deleted.'); state.reload(); cats.reload() } catch (e) { toast(e.message, 'error') }
  }

  const catList = cats.data || []
  return (
    <>
      <div className="page-head">
        <div><h1>Gallery</h1><p>Upload, caption and organise gallery photographs.</p></div>
        <button type="button" className="btn btn--outline" onClick={() => setShowCats(true)}>Categories</button>
      </div>
      <section className="card">
        <div className="toolbar">
          <label htmlFor="upcat" className="muted" style={{ fontSize: '0.85rem' }}>Upload into</label>
          <select id="upcat" className="select" value={uploadCat} onChange={(e) => setUploadCat(e.target.value)}>
            <option value="">No category</option>
            {catList.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
        </div>
        <Dropzone onFiles={upload} busy={busy} progress={progress} />
      </section>
      <section className="card">
        <div className="toolbar">
          <label htmlFor="gfilter" className="muted" style={{ fontSize: '0.85rem' }}>Show</label>
          <select id="gfilter" className="select" value={filter} onChange={(e) => setFilter(e.target.value)}>
            <option value="">All images</option>
            {catList.map((c) => <option key={c.id} value={c.slug}>{c.name} ({c.itemCount})</option>)}
          </select>
          {filter && <span className="field-hint">Reordering works best with “All images”.</span>}
        </div>
        <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="No images yet" emptyText="Upload photographs above.">
          {(list) => (
            <div className="image-grid">
              {list.map((img, i) => (
                <div key={img.id} className="image-tile">
                  <div className="image-tile__img">
                    <img src={img.thumbnailUrl || img.imageUrl} alt={img.altText} loading="lazy" />
                    {!img.isPublished && <Pill value="Hidden">Hidden</Pill>}
                  </div>
                  <div className="image-tile__body">
                    <label className="sr-only" htmlFor={`ga-${img.id}`}>Alt text</label>
                    <input id={`ga-${img.id}`} className="input" placeholder="Alt text (required)" value={drafts[img.id]?.altText ?? img.altText}
                      onChange={(e) => draft(img.id, 'altText', e.target.value)} onBlur={() => drafts[img.id] && save(img)} />
                    <label className="sr-only" htmlFor={`gc-${img.id}`}>Caption</label>
                    <input id={`gc-${img.id}`} className="input" placeholder="Caption (optional)" value={drafts[img.id]?.caption ?? img.caption ?? ''}
                      onChange={(e) => draft(img.id, 'caption', e.target.value)} onBlur={() => drafts[img.id] && save(img)} />
                    <label className="sr-only" htmlFor={`gk-${img.id}`}>Category</label>
                    <select id={`gk-${img.id}`} className="select" style={{ minHeight: 36, padding: '0.3rem 0.5rem', fontSize: '0.85rem' }}
                      value={img.categoryId ?? ''} onChange={(e) => save(img, { categoryId: e.target.value ? Number(e.target.value) : null })}>
                      <option value="">No category</option>
                      {catList.map((c) => <option key={c.id} value={c.id}>{c.name}</option>)}
                    </select>
                    <Switch checked={img.isPublished} label="Visible" onChange={(v) => save(img, { isPublished: v })} />
                  </div>
                  <div className="image-tile__actions">
                    <button type="button" className="btn-icon" disabled={i === 0 || !!filter} onClick={() => reorder(i, -1)} title="Move earlier"><Icon name="chevronLeft" /></button>
                    <button type="button" className="btn-icon" disabled={i === list.length - 1 || !!filter} onClick={() => reorder(i, 1)} title="Move later"><Icon name="chevronRight" /></button>
                    <button type="button" className="btn-icon danger" style={{ marginLeft: 'auto' }} onClick={() => remove(img)} title="Delete"><Icon name="trash" /></button>
                  </div>
                </div>
              ))}
            </div>
          )}
        </AsyncView>
      </section>
      {showCats && <CategoriesModal api={adminApi.gallery.categories} title="Gallery categories" onClose={() => { setShowCats(false); cats.reload(); state.reload() }} />}
    </>
  )
}
