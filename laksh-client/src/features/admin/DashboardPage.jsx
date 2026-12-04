import { Link } from 'react-router-dom'
import Icon from '../../components/ui/Icon'
import { AsyncView } from '../../components/ui/States'
import { useAsync } from '../../hooks/useAsync'
import { adminApi } from '../../lib/adminApi'
import { enquiryStatusLabel, formatDateTime } from '../../lib/format'
import { Pill } from './components/AdminUi'
import { useAuth } from './auth/AuthContext'

export default function DashboardPage() {
  const state = useAsync(() => adminApi.dashboard(), [])
  const { user } = useAuth()
  return (
    <>
      <div className="page-head">
        <div>
          <h1>Welcome, {user?.fullName?.split(' ')[0]}</h1>
          <p>Here’s what’s happening on your website.</p>
        </div>
        <div className="page-head__actions">
          <Link to="/admin/projects/new" className="btn"><Icon name="plus" /> New project</Link>
        </div>
      </div>
      <AsyncView state={state}>
        {(d) => (
          <>
            <div className="stat-grid">
              <Link to="/admin/enquiries?status=New" className="stat stat--accent"><div className="stat__label">New enquiries</div><div className="stat__value">{d.newEnquiries}</div></Link>
              <Link to="/admin/enquiries" className="stat"><div className="stat__label">Total enquiries</div><div className="stat__value">{d.totalEnquiries}</div></Link>
              <div className="stat"><div className="stat__label">In progress</div><div className="stat__value">{d.inProgressEnquiries}</div></div>
              <div className="stat"><div className="stat__label">Won</div><div className="stat__value">{d.wonEnquiries}</div></div>
              <Link to="/admin/projects?published=true" className="stat"><div className="stat__label">Published projects</div><div className="stat__value">{d.publishedProjects}</div></Link>
              <Link to="/admin/projects?published=false" className="stat"><div className="stat__label">Draft / hidden projects</div><div className="stat__value">{d.draftProjects}</div></Link>
              <Link to="/admin/services" className="stat"><div className="stat__label">Published services</div><div className="stat__value">{d.publishedServices}</div></Link>
              <Link to="/admin/gallery" className="stat"><div className="stat__label">Gallery images</div><div className="stat__value">{d.galleryImages}</div></Link>
            </div>
            <div className="admin-grid-2">
              <section className="card card--flush">
                <div className="card__head" style={{ padding: 'var(--space-5) var(--space-5) 0' }}>
                  <h2>Recent enquiries</h2>
                  <Link to="/admin/enquiries" className="btn btn--outline btn--sm">View all</Link>
                </div>
                {d.recentEnquiries.length === 0 ? (
                  <p className="muted" style={{ padding: 'var(--space-5)' }}>No enquiries yet. New enquiries from the website will appear here.</p>
                ) : (
                  <div className="table-wrap">
                    <table className="table">
                      <thead><tr><th>Name</th><th>Project</th><th>Status</th><th>Received</th></tr></thead>
                      <tbody>
                        {d.recentEnquiries.map((e) => (
                          <tr key={e.id}>
                            <td><Link to={`/admin/enquiries/${e.id}`}>{e.name}</Link><br /><small className="muted">{e.phone}</small></td>
                            <td>{e.projectType}<br /><small className="muted">{e.projectLocation}</small></td>
                            <td><Pill value={e.status}>{enquiryStatusLabel(e.status)}</Pill></td>
                            <td><small>{formatDateTime(e.createdAt)}</small></td>
                          </tr>
                        ))}
                      </tbody>
                    </table>
                  </div>
                )}
              </section>
              <section className="card">
                <h2>Recent activity</h2>
                {d.recentActivity.length === 0 ? <p className="muted">No activity yet.</p> : (
                  <ul className="activity">
                    {d.recentActivity.map((a, i) => (
                      <li key={i}>
                        <Icon name={a.type === 'enquiry' ? 'inbox' : 'folder'} />
                        <div>
                          {a.link ? <Link to={a.link}>{a.title}</Link> : a.title}
                          <small>{a.detail} · {formatDateTime(a.at)}</small>
                        </div>
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </div>
          </>
        )}
      </AsyncView>
    </>
  )
}
