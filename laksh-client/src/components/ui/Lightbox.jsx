import { useCallback, useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import Icon from './Icon'

/** Accessible lightbox: focus trapped on close button, Esc closes, arrow keys navigate. */
export default function Lightbox({ images, index, onClose, onIndex }) {
  const closeRef = useRef(null)
  const count = images.length
  const img = images[index]
  const go = useCallback((d) => onIndex((index + d + count) % count), [index, count, onIndex])

  useEffect(() => {
    const prev = document.activeElement
    closeRef.current?.focus()
    const onKey = (e) => {
      if (e.key === 'Escape') onClose()
      else if (e.key === 'ArrowRight') go(1)
      else if (e.key === 'ArrowLeft') go(-1)
      else if (e.key === 'Tab') {
        const f = [...document.querySelectorAll('.lightbox button')]
        if (!f.length) return
        const first = f[0], last = f[f.length - 1]
        if (e.shiftKey && document.activeElement === first) { e.preventDefault(); last.focus() }
        else if (!e.shiftKey && document.activeElement === last) { e.preventDefault(); first.focus() }
      }
    }
    document.addEventListener('keydown', onKey)
    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    return () => {
      document.removeEventListener('keydown', onKey)
      document.body.style.overflow = overflow
      prev?.focus?.()
    }
  }, [go, onClose])

  if (!img) return null
  return createPortal(
    <div className="lightbox" role="dialog" aria-modal="true" aria-label="Image viewer">
      <div className="lightbox__bar">
        <span>{index + 1} / {count}</span>
        <button ref={closeRef} type="button" className="icon-btn" onClick={onClose} aria-label="Close image viewer">
          <Icon name="close" />
        </button>
      </div>
      <div className="lightbox__stage" onClick={(e) => e.target === e.currentTarget && onClose()}>
        <img src={img.imageUrl} alt={img.altText} />
        {count > 1 && (
          <>
            <button type="button" className="icon-btn lightbox__nav lightbox__nav--prev" onClick={() => go(-1)} aria-label="Previous image">
              <Icon name="chevronLeft" />
            </button>
            <button type="button" className="icon-btn lightbox__nav lightbox__nav--next" onClick={() => go(1)} aria-label="Next image">
              <Icon name="chevronRight" />
            </button>
          </>
        )}
      </div>
      <p className="lightbox__caption" aria-live="polite">{img.caption || img.altText}</p>
    </div>,
    document.body,
  )
}
