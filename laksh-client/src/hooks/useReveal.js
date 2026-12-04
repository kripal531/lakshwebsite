import { useEffect } from 'react'

let started = false

/**
 * Scroll-reveal: adds .is-visible to every .reveal element once it is in (or above) the viewport.
 * Checks on scroll/resize and whenever the DOM changes (content that renders after data loads),
 * so content can never stay hidden.
 */
function start() {
  if (started || typeof window === 'undefined') return
  started = true
  const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  let queued = false

  const check = () => {
    queued = false
    const limit = window.innerHeight * 0.95
    document.querySelectorAll('.reveal:not(.is-visible)').forEach((el) => {
      if (reduce || el.getBoundingClientRect().top < limit) el.classList.add('is-visible')
    })
  }
  const schedule = () => {
    if (queued) return
    queued = true
    requestAnimationFrame(check)
  }

  check()
  window.addEventListener('scroll', schedule, { passive: true })
  window.addEventListener('resize', schedule)
  new MutationObserver(schedule).observe(document.body, { childList: true, subtree: true })
}

// eslint-disable-next-line no-unused-vars
export function useReveal(_key) {
  useEffect(() => { start() }, [])
}
