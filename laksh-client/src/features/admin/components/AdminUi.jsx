import { createContext, useCallback, useContext, useEffect, useRef, useState } from 'react'
import { createPortal } from 'react-dom'
import Icon from '../../../components/ui/Icon'
import { adminApi } from '../../../lib/adminApi'

/* ---------------- Toasts ---------------- */
const ToastContext = createContext(() => {})
export function ToastProvider({ children }) {
  const [toasts, setToasts] = useState([])
  const push = useCallback((message, type = 'success') => {
    const id = Math.random().toString(36).slice(2)
    setToasts((t) => [...t, { id, message, type }])
    setTimeout(() => setToasts((t) => t.filter((x) => x.id !== id)), type === 'error' ? 6000 : 3500)
  }, [])
  return (
    <ToastContext.Provider value={push}>
      {children}
      <div className="toast-stack" role="status" aria-live="polite">
        {toasts.map((t) => (
          <div key={t.id} className={`toast toast--${t.type}`}>
            <Icon name={t.type === 'error' ? 'alert' : 'checkCircle'} />
            <span>{t.message}</span>
          </div>
        ))}
      </div>
    </ToastContext.Provider>
  )
}
// eslint-disable-next-line react-refresh/only-export-components
export const useToast = () => useContext(ToastContext)

/* ---------------- Modal + confirm ---------------- */
export function Modal({ title, onClose, children, footer }) {
  const ref = useRef(null)
  useEffect(() => {
    const prev = document.activeElement
    ref.current?.querySelector('input, textarea, select, button')?.focus()
    const onKey = (e) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    return () => { document.removeEventListener('keydown', onKey); prev?.focus?.() }
  }, [onClose])
  return createPortal(
    <div className="modal-backdrop" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
      <div className="modal" role="dialog" aria-modal="true" aria-labelledby="modal-title" ref={ref}>
        <h2 id="modal-title">{title}</h2>
        {children}
        {footer && <div className="modal__actions">{footer}</div>}
      </div>
    </div>,
    document.body,
  )
}

const ConfirmContext = createContext(async () => false)
export function ConfirmProvider({ children }) {
  const [state, setState] = useState(null)
  const confirm = useCallback((opts) => new Promise((resolve) => setState({ ...opts, resolve })), [])
  const close = (v) => { state?.resolve(v); setState(null) }
  return (
    <ConfirmContext.Provider value={confirm}>
      {children}
      {state && (
        <Modal title={state.title || 'Are you sure?'} onClose={() => close(false)}
          footer={<>
            <button type="button" className="btn btn--outline" onClick={() => close(false)}>Cancel</button>
            <button type="button" className={`btn ${state.danger !== false ? 'btn--danger' : ''}`} onClick={() => close(true)}>
              {state.confirmLabel || 'Delete'}
            </button>
          </>}>
          <p className="muted">{state.message}</p>
        </Modal>
      )}
    </ConfirmContext.Provider>
  )
}
// eslint-disable-next-line react-refresh/only-export-components
export const useConfirm = () => useContext(ConfirmContext)

/* ---------------- Form bits ---------------- */
export function Field({ label, optional, error, hint, children, id, className = '' }) {
  return (
    <div className={`field ${className}`}>
      {label && <label htmlFor={id}>{label}{optional && <span className="optional">(optional)</span>}</label>}
      {children}
      {hint && !error && <span className="field-hint">{hint}</span>}
      {error && <span className="field-error" role="alert"><Icon name="alert" size={14} />{Array.isArray(error) ? error[0] : error}</span>}
    </div>
  )
}

export function Switch({ checked, onChange, label, disabled }) {
  return (
    <label className="switch">
      <input type="checkbox" role="switch" checked={!!checked} disabled={disabled} onChange={(e) => onChange(e.target.checked)} />
      <span>{label}</span>
    </label>
  )
}

export function Pill({ value, children }) {
  return <span className={`pill pill--${value}`}>{children || value}</span>
}

/** Handles a form object, field-level server errors and save state. */
// eslint-disable-next-line react-refresh/only-export-components
export function useFormState(initial) {
  const [values, setValues] = useState(initial)
  const [errors, setErrors] = useState({})
  const [saving, setSaving] = useState(false)
  const set = (k) => (e) => {
    const v = e?.target ? (e.target.type === 'checkbox' ? e.target.checked : e.target.value) : e
    setValues((s) => ({ ...s, [k]: v }))
    if (errors[k]) setErrors((x) => ({ ...x, [k]: undefined }))
  }
  const submit = (fn, toast) => async (e) => {
    e?.preventDefault?.()
    setSaving(true)
    setErrors({})
    try {
      return await fn(values)
    } catch (err) {
      if (err.errors) setErrors(err.errors)
      toast?.(err.message, 'error')
    } finally {
      setSaving(false)
    }
  }
  return { values, setValues, errors, saving, set, submit }
}

/** Single image field: upload → URL. */
export function ImageUploadField({ label, value, onChange, folder = 'content', hint }) {
  const toast = useToast()
  const [busy, setBusy] = useState(false)
  const inputRef = useRef(null)
  const onFile = async (file) => {
    if (!file) return
    setBusy(true)
    try {
      const res = await adminApi.uploadImage(file, folder)
      onChange(res.url)
      toast('Image uploaded.')
    } catch (err) {
      toast(err.message, 'error')
    } finally {
      setBusy(false)
      if (inputRef.current) inputRef.current.value = ''
    }
  }
  return (
    <div className="field">
      <span className="label">{label}</span>
      <div className="single-image">
        <div className="single-image__preview">{value ? <img src={value} alt="" /> : 'No image'}</div>
        <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
          <button type="button" className="btn btn--outline btn--sm" disabled={busy} onClick={() => inputRef.current?.click()}>
            <Icon name="upload" /> {busy ? 'Uploading…' : value ? 'Replace' : 'Upload'}
          </button>
          {value && <button type="button" className="btn btn--outline btn--sm" onClick={() => onChange('')}>Remove</button>}
        </div>
        <input ref={inputRef} type="file" accept="image/jpeg,image/png,image/webp" hidden onChange={(e) => onFile(e.target.files?.[0])} />
      </div>
      {hint && <span className="field-hint">{hint}</span>}
    </div>
  )
}

/** Multi-file drop zone with progress. */
export function Dropzone({ onFiles, busy, progress, label = 'Drop images here or click to choose' }) {
  const [over, setOver] = useState(false)
  const inputRef = useRef(null)
  const handle = (list) => {
    const files = [...(list || [])].filter((f) => /image\/(jpeg|png|webp)/.test(f.type))
    if (files.length) onFiles(files)
  }
  return (
    <div>
      <div
        className={`dropzone ${over ? 'is-over' : ''}`}
        role="button" tabIndex={0}
        onClick={() => !busy && inputRef.current?.click()}
        onKeyDown={(e) => (e.key === 'Enter' || e.key === ' ') && (e.preventDefault(), inputRef.current?.click())}
        onDragOver={(e) => { e.preventDefault(); setOver(true) }}
        onDragLeave={() => setOver(false)}
        onDrop={(e) => { e.preventDefault(); setOver(false); if (!busy) handle(e.dataTransfer.files) }}
        aria-disabled={busy}
      >
        <Icon name="upload" />
        <strong>{busy ? `Uploading… ${progress ?? 0}%` : label}</strong>
        <span style={{ fontSize: '0.82rem' }}>JPG, PNG or WebP · up to 10 MB each · max 20 at a time. Images are optimised automatically.</span>
        {busy && <div className="progress" aria-hidden="true"><span style={{ width: `${progress ?? 0}%` }} /></div>}
      </div>
      <input ref={inputRef} type="file" multiple accept="image/jpeg,image/png,image/webp" hidden
        onChange={(e) => { handle(e.target.files); e.target.value = '' }} />
    </div>
  )
}

/** Move item up/down helpers for reorderable lists. */
// eslint-disable-next-line react-refresh/only-export-components
export const move = (list, index, delta) => {
  const next = [...list]
  const j = index + delta
  if (j < 0 || j >= next.length) return list
  ;[next[index], next[j]] = [next[j], next[index]]
  return next
}
