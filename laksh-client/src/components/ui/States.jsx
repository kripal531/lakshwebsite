import Icon from './Icon'

export function Loading({ label = 'Loading…' }) {
  return (
    <div className="state" role="status" aria-live="polite">
      <div className="spinner" />
      <p className="sr-only">{label}</p>
    </div>
  )
}

export function ErrorState({ error, onRetry, title = 'We couldn’t load this content' }) {
  return (
    <div className="state" role="alert">
      <Icon name="alert" />
      <h3>{title}</h3>
      <p>{error?.message || 'Please try again in a moment.'}</p>
      {onRetry && (
        <button type="button" className="btn btn--outline btn--sm" onClick={onRetry}>
          Try again
        </button>
      )}
    </div>
  )
}

export function EmptyState({ icon = 'image', title, children }) {
  return (
    <div className="state">
      <Icon name={icon} />
      <h3>{title}</h3>
      {children && <div>{children}</div>}
    </div>
  )
}

/** Renders loading / error / empty / content consistently. */
export function AsyncView({ state, empty, emptyTitle, emptyText, children }) {
  if (state.loading && state.data === undefined) return <Loading />
  if (state.error && state.data === undefined) return <ErrorState error={state.error} onRetry={state.reload} />
  if (empty?.(state.data)) return <EmptyState title={emptyTitle}>{emptyText}</EmptyState>
  return children(state.data)
}
