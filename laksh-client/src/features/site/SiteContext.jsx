import { createContext, useContext, useMemo } from 'react'
import { useAsync } from '../../hooks/useAsync'
import { publicApi } from '../../lib/publicApi'
import { lines } from '../../lib/format'

const SiteContext = createContext({ settings: null, services: [], loading: true })

export function SiteProvider({ children }) {
  const settings = useAsync(() => publicApi.siteSettings(), [])
  const services = useAsync(() => publicApi.services(), [])

  const value = useMemo(() => ({
    settings: settings.data || null,
    services: services.data || [],
    serviceAreas: lines(settings.data?.serviceAreas),
    loading: settings.loading,
    error: settings.error,
    reload: () => { settings.reload(); services.reload() },
  }), [settings, services])

  return <SiteContext.Provider value={value}>{children}</SiteContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export const useSite = () => useContext(SiteContext)
