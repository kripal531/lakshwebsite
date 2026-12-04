/**
 * Clearly labelled placeholder shown until the owner uploads real photographs
 * (the brief forbids stand-in stock images being passed off as real work).
 */
export function ImagePlaceholder({ label = 'Photograph to be added', dark = false, className = '' }) {
  return (
    <div className={`ph ${dark ? 'ph--dark' : ''} ${className}`} role="img" aria-label={`Placeholder: ${label}`}>
      <svg className="ph__art" viewBox="0 0 400 300" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
        <g fill="none" stroke="currentColor" strokeWidth="0.8">
          <path d="M60 260V140l70-50 70 50v120M200 260V110l80-40 80 40v150" />
          <path d="M100 260v-60a30 30 0 0 1 60 0v60M240 260v-70a40 40 0 0 1 80 0v70" />
          <path d="M20 260h360" />
          <path d="M228 140h104M228 160h104" strokeDasharray="3 5" />
        </g>
      </svg>
      <span className="ph__label">{label}</span>
    </div>
  )
}

/** Image with lazy loading and placeholder fallback. */
export function SmartImage({ src, alt, placeholder, eager = false, className = '', sizes, dark }) {
  if (!src) return <ImagePlaceholder label={placeholder} dark={dark} />
  return (
    <img
      src={src}
      alt={alt}
      loading={eager ? 'eager' : 'lazy'}
      decoding="async"
      fetchPriority={eager ? 'high' : undefined}
      sizes={sizes}
      className={className}
    />
  )
}
