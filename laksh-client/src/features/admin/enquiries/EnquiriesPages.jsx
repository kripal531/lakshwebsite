import { useEffect, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import Icon from '../../../components/ui/Icon'
import { AsyncView } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { ENQUIRY_STATUSES, PROJECT_TYPES, enquiryStatusLabel, formatDateTime, telHref, waHref } from '../../../lib/format'
import { Pill, useConfirm, useToast } from '../components/AdminUi'

export function EnquiriesPage() {
  const [params, setParams] = useSearchParams()
  const toast = useToast()
  const [search, setSearch] = useState(params.get('search') || '')
  const filters = {
    status: params.get('status') || undefined,
    projectType: params.get('projectType') || undefined,
    search: params.get('search') || undefined,
    from: params.get('from') || undefined,
    to: params.get('to') || undefined,
    sort: params.get('sort') || undefined,
    page: Number(params.get('page') || 1),
    pageSize: 20,
  }
  const key = params.toString()
  const state = useAsync(() => adminApi.enquiries.list(filters), [key])

  // Debounced search box
  useEffect(() => {
    const t = setTimeout(() => {
      if ((params.get('search') || '') !== search) update({ search })
    }, 400)
    return () => clearTimeout(t)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [search])

  function update(patch) {
    const next = new URLSearchParams(params)
    Object.entries(patch).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    if (!('page' in patch)) next.delete('page')
    setParams(next)
  }

  const exportCsv = async () => {
    try { await adminApi.enquiries.exportCsv({ ...filters, page: undefined, pageSize: undefined }) }
    catch (e) { toast(e.message, 'error') }
  }

  return (
    <>
      <div className="page-head">
        <div><h1>Enquiries</h1><p>Leads submitted through the website contact form.</p></div>
        <div className="page-head__actions">
          <button type="button" className="btn btn--outline" onClick={exportCsv}><Icon name="download" /> Export CSV</button>
        </div>
      </div>
      <div className="toolbar" role="search">
        <label className="sr-only" htmlFor="q">Search enquiries</label>
        <input id="q" className="input search" placeholder="Search name, phone, email, location…" value={search} onChange={(e) => setSearch(e.target.value)} />
        <label className="sr-only" htmlFor="st">Status</label>
        <select id="st" className="select" value={filters.status || ''} onChange={(e) => update({ status: e.target.value })}>
          <option value="">All statuses</option>
          {ENQUIRY_STATUSES.map((s) => <option key={s.value} value={s.value}>{s.label}</option>)}
        </select>
        <label className="sr-only" htmlFor="pt">Project type</label>
        <select id="pt" className="select" value={filters.projectType || ''} onChange={(e) => update({ projectType: e.target.value })}>
          <option value="">All project types</option>
          {PROJECT_TYPES.map((t) => <option key={t}>{t}</option>)}
        </select>
        <label className="sr-only" htmlFor="from">From date</label>
        <input id="from" type="date" className="input" value={filters.from || ''} onChange={(e) => update({ from: e.target.value })} title="From date" />
        <label className="sr-only" htmlFor="to">To date</label>
        <input id="to" type="date" className="input" value={filters.to || ''} onChange={(e) => update({ to: e.target.value })} title="To date" />
        {key && <button type="button" className="btn btn--outline btn--sm" onClick={() => { setSearch(''); setParams({}) }}>Clear</button>}
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.items?.length} emptyTitle="No enquiries found"
          emptyText={key ? 'Try changing the filters.' : 'New enquiries from the website will appear here.'}>
          {(d) => (
            <>
              <div className="table-wrap">
                <table className="table">
                  <thead><tr><th>Name</th><th>Contact</th><th>Project</th><th>Status</th><th>Received</th></tr></thead>
                  <tbody>
                    {d.items.map((e) => (
                      <tr key={e.id}>
                        <td><Link to={`/admin/enquiries/${e.id}`}>{e.name}</Link></td>
                        <td>{e.phone}{e.email && <><br /><small className="muted">{e.email}</small></>}</td>
                        <td>{e.projectType}<br /><small className="muted">{e.projectLocation}</small></td>
                        <td><Pill value={e.status}>{enquiryStatusLabel(e.status)}</Pill></td>
                        <td><small>{formatDateTime(e.createdAt)}</small></td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
              {d.totalPages > 1 && (
                <div className="pagination" style={{ padding: 'var(--space-4)', marginTop: 0 }}>
                  <button type="button" className="btn btn--outline btn--sm" disabled={d.page <= 1} onClick={() => update({ page: d.page - 1 })}>Previous</button>
                  <span className="muted">Page {d.page} of {d.totalPages} · {d.totalCount} enquiries</span>
                  <button type="button" className="btn btn--outline btn--sm" disabled={d.page >= d.totalPages} onClick={() => update({ page: d.page + 1 })}>Next</button>
                </div>
              )}
            </>
          )}
        </AsyncView>
      </div>
    </>
  )
}

export function EnquiryDetailPage() {
  const { id } = useParams()
  const navigate = useNavigate()
  const toast = useToast()
  const confirm = useConfirm()
  const state = useAsync(() => adminApi.enquiries.get(id), [id])
  const [note, setNote] = useState('')
  const [busy, setBusy] = useState(false)

  const setStatus = async (status) => {
    try {
      state.setData(await adminApi.enquiries.status(id, status))
      toast('Status updated.')
    } catch (e) { toast(e.message, 'error') }
  }
  const addNote = async (e) => {
    e.preventDefault()
    if (!note.trim()) return
    setBusy(true)
    try {
      state.setData(await adminApi.enquiries.addNote(id, note.trim()))
      setNote('')
      toast('Note added.')
    } catch (err) { toast(err.message, 'error') } finally { setBusy(false) }
  }
  const archive = async () => {
    if (!(await confirm({ title: 'Archive this enquiry?', message: 'It will be hidden from lists but kept in the database for your records.', confirmLabel: 'Archive' }))) return
    try {
      await adminApi.enquiries.remove(id)
      toast('Enquiry archived.')
      navigate('/admin/enquiries')
    } catch (e) { toast(e.message, 'error') }
  }

  return (
    <AsyncView state={state}>
      {(e) => (
        <>
          <div className="page-head">
            <div>
              <Link to="/admin/enquiries" className="muted" style={{ textDecoration: 'none' }}>← Enquiries</Link>
              <h1>{e.name}</h1>
              <p>Received {formatDateTime(e.createdAt)}</p>
            </div>
            <div className="page-head__actions">
              {telHref(e.phone) && <a href={telHref(e.phone)} className="btn btn--outline"><Icon name="phone" /> Call</a>}
              {waHref(e.phone) && <a href={waHref(e.phone)} target="_blank" rel="noopener noreferrer" className="btn btn--outline"><Icon name="whatsapp" /> WhatsApp</a>}
              <button type="button" className="btn btn--outline" onClick={archive}><Icon name="trash" /> Archive</button>
            </div>
          </div>
          <div className="edit-layout">
            <div>
              <section className="card">
                <h2>Enquiry details</h2>
                <dl className="kv">
                  <div><dt>Phone</dt><dd>{e.phone}</dd></div>
                  <div><dt>Email</dt><dd>{e.email ? <a href={`mailto:${e.email}`}>{e.email}</a> : '—'}</dd></div>
                  <div><dt>Project type</dt><dd>{e.projectType}</dd></div>
                  <div><dt>Location</dt><dd>{e.projectLocation}</dd></div>
                  <div><dt>Approx. area</dt><dd>{e.approxArea || '—'}</dd></div>
                  <div><dt>Budget</dt><dd>{e.budgetRange || '—'}</dd></div>
                  <div><dt>Preferred contact time</dt><dd>{e.preferredContactTime || '—'}</dd></div>
                  <div><dt>Consent</dt><dd>{e.consentGiven ? 'Given' : 'Not given'}</dd></div>
                  <div className="full"><dt>Description</dt><dd style={{ whiteSpace: 'pre-line' }}>{e.description}</dd></div>
                </dl>
              </section>
              <section className="card">
                <h2>Internal notes</h2>
                <form onSubmit={addNote} style={{ display: 'grid', gap: 'var(--space-3)', marginBottom: 'var(--space-5)' }}>
                  <label className="sr-only" htmlFor="note">Add a note</label>
                  <textarea id="note" className="textarea" rows={3} placeholder="Add a note (visible to admin users only)…" value={note} onChange={(ev) => setNote(ev.target.value)} maxLength={2000} />
                  <div><button type="submit" className="btn btn--sm" disabled={busy || !note.trim()}>Add note</button></div>
                </form>
                {e.notes.length === 0 ? <p className="muted">No notes yet.</p> : (
                  <ul className="timeline">
                    {e.notes.map((n) => (
                      <li key={n.id}>{n.note}<small>{n.createdBy || 'System'} · {formatDateTime(n.createdAt)}</small></li>
                    ))}
                  </ul>
                )}
              </section>
            </div>
            <aside className="card">
              <h2>Status</h2>
              <div style={{ marginBottom: 'var(--space-4)' }}><Pill value={e.status}>{enquiryStatusLabel(e.status)}</Pill></div>
              <div style={{ display: 'grid', gap: 6 }}>
                {ENQUIRY_STATUSES.map((s) => (
                  <button key={s.value} type="button" className={`btn btn--sm ${e.status === s.value ? '' : 'btn--outline'}`}
                    aria-pressed={e.status === s.value} onClick={() => e.status !== s.value && setStatus(s.value)}>
                    {s.label}
                  </button>
                ))}
              </div>
              <p className="field-hint" style={{ marginTop: 'var(--space-4)' }}>Status changes are recorded in the notes timeline.</p>
            </aside>
          </div>
        </>
      )}
    </AsyncView>
  )
}
