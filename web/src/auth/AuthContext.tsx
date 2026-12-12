import { useCallback, useEffect, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { api, SESSION_EXPIRED_EVENT } from '../api/client'
import type { SteamLoginResponse } from '../api/types'
import { tokenStorage } from './tokenStorage'
import { AuthContext } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => tokenStorage.get())
  const [role, setRole] = useState<string | null>(() => tokenStorage.getRole())

  const loginWithSteamCode = useCallback(async (code: string) => {
    const { data } = await api.post<SteamLoginResponse>('/api/auth/steam/exchange', { code })
    tokenStorage.set(data.token, data.expiresAt, data.role)
    setToken(data.token)
    setRole(data.role)
  }, [])

  const logout = useCallback(() => {
    tokenStorage.clear()
    setToken(null)
    setRole(null)
  }, [])

  const queryClient = useQueryClient()
  useEffect(() => {
    const onExpired = () => {
      logout()
      queryClient.clear()
    }
    window.addEventListener(SESSION_EXPIRED_EVENT, onExpired)
    return () => window.removeEventListener(SESSION_EXPIRED_EVENT, onExpired)
  }, [logout, queryClient])

  const value = useMemo(
      () => ({ isAuthenticated: token !== null, role, loginWithSteamCode, logout }),
      [token, role, loginWithSteamCode, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
