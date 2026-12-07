import { useCallback, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { api } from '../api/client'
import type {LoginResponse, SteamLoginResponse} from '../api/types'
import { tokenStorage } from './tokenStorage'
import { AuthContext } from './useAuth'

export function AuthProvider({ children }: { children: ReactNode }) {
  const [token, setToken] = useState<string | null>(() => tokenStorage.get())
  const [role, setRole] = useState<string | null>(() => tokenStorage.getRole())

  const login = useCallback(async (username: string, password: string) => {
    const { data } = await api.post<LoginResponse>('/api/auth/login', { username, password })
    tokenStorage.set(data.token, data.expiresAt)
    setToken(data.token)
    setRole('Admin')
  }, [])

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

  const value = useMemo(
      () => ({ isAuthenticated: token !== null, role, login, loginWithSteamCode, logout }),
      [token, role, login, loginWithSteamCode, logout],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}
