import { createContext, useContext } from 'react'

export interface AuthContextValue {
  isAuthenticated: boolean
  role: string | null
  login: (username: string, password: string) => Promise<void>
  loginWithSteamCode: (code: string) => Promise<void>
  logout: () => void
}

export const AuthContext = createContext<AuthContextValue | null>(null)

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth must be used inside AuthProvider')
  return context
}
