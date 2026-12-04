import { useLocation } from 'react-router-dom'
import { useSite } from '../../features/site/SiteContext'

/**
 * Per-page SEO using React 19's native metadata hoisting:
 * <title>, <meta> and <link> rendered here are moved into <head>.
 */
export default function Seo({ title, description, image, type = 'website', noindex = false, jsonLd }) {
  const { settings } = useSite()
  const { pathname } = useLocation()
  const siteName = settings?.businessName || 'Laksh Suthar'
  const fullTitle = title ? `${title} | ${siteName}` : settings?.defaultMetaTitle || siteName
  const desc = description || settings?.defaultMetaDescription || ''
  const origin = import.meta.env.VITE_SITE_URL || window.location.origin
  const canonical = `${origin}${pathname === '/' ? '/' : pathname.replace(/\/$/, '')}`
  const img = image ? (image.startsWith('http') ? image : `${origin}${image}`) : null

  return (
    <>
      <title>{fullTitle}</title>
      <meta name="description" content={desc} />
      <link rel="canonical" href={canonical} />
      {noindex && <meta name="robots" content="noindex,nofollow" />}
      <meta property="og:site_name" content={siteName} />
      <meta property="og:title" content={fullTitle} />
      <meta property="og:description" content={desc} />
      <meta property="og:type" content={type} />
      <meta property="og:url" content={canonical} />
      <meta property="og:locale" content="en_IN" />
      {img && <meta property="og:image" content={img} />}
      <meta name="twitter:card" content={img ? 'summary_large_image' : 'summary'} />
      {jsonLd && <script type="application/ld+json">{JSON.stringify(jsonLd)}</script>}
    </>
  )
}
