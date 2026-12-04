import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import Icon from '../../../components/ui/Icon'
import { AsyncView } from '../../../components/ui/States'
import { useAsync } from '../../../hooks/useAsync'
import { adminApi } from '../../../lib/adminApi'
import { formatDateTime } from '../../../lib/format'
import { useAuth } from '../auth/AuthContext'
import { Field, Modal, Pill, Switch, useFormState, useToast } from '../components/AdminUi'

const PASSWORD_HINT = 'At least 10 characters, with an uppercase letter, a lowercase letter and a number.'

export function UsersPage() {
  const toast = useToast()
  const { user: me } = useAuth()
  const state = useAsync(() => adminApi.users.list(), [])
  const [modal, setModal] = useState(null)

  return (
    <>
      <div className="page-head">
        <div><h1>Admin users</h1><p>Admins can manage everything. Editors can manage content and enquiries, but not settings or users.</p></div>
        <button type="button" className="btn" onClick={() => setModal({ type: 'create' })}><Icon name="plus" /> Add user</button>
      </div>
      <div className="card card--flush">
        <AsyncView state={state} empty={(d) => !d?.length} emptyTitle="No users">
          {(list) => (
            <div className="table-wrap">
              <table className="table">
                <thead><tr><th>Name</th><th>Role</th><th>Status</th><th>Last sign-in</th><th><span className="sr-only">Actions</span></th></tr></thead>
                <tbody>
                  {list.map((u) => (
                    <tr key={u.id}>
                      <td><strong>{u.fullName}</strong>{u.id === me?.id && ' (you)'}<br /><small className="muted">{u.email}</small></td>
                      <td>{u.role}</td>
                      <td>{u.isActive ? <Pill value="Published">Active</Pill> : <Pill value="Hidden">Disabled</Pill>}</td>
                      <td><small>{formatDateTime(u.lastLoginAt)}</small></td>
                      <td><div className="actions">
                        <button type="button" className="btn btn--outline btn--sm" onClick={() => setModal({ type: 'edit', user: u })}>Edit</button>
                        <button type="button" className="btn btn--outline btn--sm" onClick={() => setModal({ type: 'reset', user: u })}>Reset password</button>
                      </div></td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </AsyncView>
      </div>
      {modal && <UserModal modal={modal} onClose={() => setModal(null)} onDone={(msg) => { toast(msg); setModal(null); state.reload() }} />}
    </>
  )
}

function UserModal({ modal, onClose, onDone }) {
  const toast = useToast()
  const u = modal.user
  const f = useFormState({ email: u?.email || '', fullName: u?.fullName || '', role: u?.role || 'Editor', isActive: u?.isActive ?? true, password: '' })
  const v = f.values
  const save = f.submit(async (vals) => {
    if (modal.type === 'create') {
      await adminApi.users.create({ email: vals.email, fullName: vals.fullName, password: vals.password, role: vals.role })
      onDone('User created.')
    } else if (modal.type === 'edit') {
      await adminApi.users.update(u.id, { fullName: vals.fullName, role: vals.role, isActive: vals.isActive })
      onDone('User saved.')
    } else {
      await adminApi.users.resetPassword(u.id, vals.password)
      onDone('Password reset. The user will need to sign in again.')
    }
  }, toast)
  const title = { create: 'Add user', edit: 'Edit user', reset: `Reset password — ${u?.fullName}` }[modal.type]
  return (
    <Modal title={title} onClose={onClose}>
      <form onSubmit={save} noValidate style={{ display: 'grid', gap: 'var(--space-4)' }}>
        {modal.type === 'create' && <Field id="ue" label="Email" error={f.errors.email}><input id="ue" type="email" className="input" value={v.email} onChange={f.set('email')} autoComplete="off" /></Field>}
        {modal.type !== 'reset' && (
          <>
            <Field id="un" label="Full name" error={f.errors.fullName}><input id="un" className="input" value={v.fullName} onChange={f.set('fullName')} /></Field>
            <Field id="ur" label="Role" error={f.errors.role}>
              <select id="ur" className="select" value={v.role} onChange={f.set('role')}><option>Admin</option><option>Editor</option></select>
            </Field>
          </>
        )}
        {modal.type === 'edit' && <Switch checked={v.isActive} onChange={f.set('isActive')} label="Account active" />}
        {modal.type !== 'edit' && (
          <Field id="up" label={modal.type === 'reset' ? 'New password' : 'Password'} error={f.errors.password || f.errors.newPassword} hint={PASSWORD_HINT}>
            <input id="up" type="password" className="input" value={v.password} onChange={f.set('password')} autoComplete="new-password" />
          </Field>
        )}
        <div className="modal__actions">
          <button type="button" className="btn btn--outline" onClick={onClose}>Cancel</button>
          <button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Save'}</button>
        </div>
      </form>
    </Modal>
  )
}

export function AccountPage() {
  const toast = useToast()
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const f = useFormState({ currentPassword: '', newPassword: '', confirm: '' })
  const v = f.values
  const [mismatch, setMismatch] = useState(false)
  const save = f.submit(async (vals) => {
    if (vals.newPassword !== vals.confirm) { setMismatch(true); return }
    setMismatch(false)
    await adminApi.auth.changePassword({ currentPassword: vals.currentPassword, newPassword: vals.newPassword })
    toast('Password changed. Please sign in again.')
    await logout()
    navigate('/admin/login', { replace: true })
  }, toast)
  return (
    <>
      <div className="page-head"><div><h1>My account</h1><p>{user?.fullName} · {user?.email} · {user?.role}</p></div></div>
      <section className="card" style={{ maxWidth: 560 }}>
        <h2>Change password</h2>
        <form onSubmit={save} noValidate style={{ display: 'grid', gap: 'var(--space-4)' }}>
          <Field id="cp" label="Current password" error={f.errors.currentPassword}><input id="cp" type="password" className="input" value={v.currentPassword} onChange={f.set('currentPassword')} autoComplete="current-password" /></Field>
          <Field id="np" label="New password" error={f.errors.newPassword} hint={PASSWORD_HINT}><input id="np" type="password" className="input" value={v.newPassword} onChange={f.set('newPassword')} autoComplete="new-password" /></Field>
          <Field id="cf" label="Confirm new password" error={mismatch && 'Passwords do not match.'}><input id="cf" type="password" className="input" value={v.confirm} onChange={f.set('confirm')} autoComplete="new-password" /></Field>
          <div><button type="submit" className="btn" disabled={f.saving}>{f.saving ? 'Saving…' : 'Change password'}</button></div>
        </form>
      </section>
    </>
  )
}
