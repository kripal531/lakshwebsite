import { createContext, useCallback, useContext, useEffect, useMemo, useState } from 'react'
import { Navigate, useLocation } from 'react-router-dom'
import { adminApi } from '../../../lib/adminApi'
import { setUnauthorizedHandler, tokenStore } from '../../../lib/apiClient'
import { Loading } from '../../../components/ui/States'

const AuthContext = createContext(null)

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null)
  const [checking, setChecking] = useState(!!tokenStore.get())

  useEffect(() => {
    setUnauthorizedHandler(() => setUser(null))
    if (!tokenStore.get()) return
    adminApi.auth.me()
      .then(setUser)
      .catch(() => tokenStore.clear())
      .finally(() => setChecking(false))
  }, [])

  const login = useCallback(async (email, password) => {
    const res = await adminApi.auth.login({ email, password })
    tokenStore.set(res.token)
    setUser(res.user)
    return res.user
  }, [])

  const logout = useCallback(async () => {
    try { await adminApi.auth.logout() } catch { /* token may already be invalid */ }
    tokenStore.clear()
    setUser(null)
  }, [])

  const value = useMemo(() => ({ user, checking, login, logout, isAdmin: user?.role === 'Admin' }), [user, checking, login, logout])
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export const useAuth = () => useContext(AuthContext)

export function RequireAuth({ children, adminOnly = false }) {
  const { user, checking, isAdmin } = useAuth()
  const location = useLocation()
  if (checking) return <div style={{ minHeight: '60vh', display: 'grid', placeItems: 'center' }}><Loading /></div>
  if (!user) return <Navigate to="/admin/login" replace state={{ from: location.pathname }} />
  if (adminOnly && !isAdmin) return <Navigate to="/admin" replace />
  return children
}
