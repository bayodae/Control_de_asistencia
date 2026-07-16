import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from 'react'
import { api, clearAccessToken, getAccessToken, normalizeSession, setAccessToken } from '../api/client'
import { endpoints } from '../api/endpoints'
import type { LoginResponse, UserSession } from '../types'

interface AuthContextValue {
  user: UserSession | null
  isAuthenticated: boolean
  isLoading: boolean
  login: (usuarioOEmail: string, password: string) => Promise<void>
  logout: () => void
  refreshUser: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | undefined>(undefined)

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<UserSession | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  const logout = useCallback(() => {
    clearAccessToken()
    setUser(null)
  }, [])

  const refreshUser = useCallback(async () => {
    if (!getAccessToken()) {
      setUser(null)
      setIsLoading(false)
      return
    }
    try {
      const response = await api.get<UserSession>(endpoints.auth.me)
      setUser(normalizeSession(response))
    } catch {
      logout()
    } finally {
      setIsLoading(false)
    }
  }, [logout])

  useEffect(() => {
    void refreshUser()
  }, [refreshUser])

  useEffect(() => {
    const handleUnauthorized = () => logout()
    window.addEventListener('sicad:unauthorized', handleUnauthorized)
    return () => window.removeEventListener('sicad:unauthorized', handleUnauthorized)
  }, [logout])

  const login = useCallback(async (usuarioOEmail: string, password: string) => {
    const response = await api.post<LoginResponse>(endpoints.auth.login, {
      usuarioOEmail,
      password,
    })
    const token = response.token ?? response.accessToken
    if (!token) throw new Error('El servidor no devolvió un token de acceso válido.')
    setAccessToken(token)
    setUser(normalizeSession(response))
  }, [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      isAuthenticated: Boolean(user && getAccessToken()),
      isLoading,
      login,
      logout,
      refreshUser,
    }),
    [user, isLoading, login, logout, refreshUser],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth(): AuthContextValue {
  const context = useContext(AuthContext)
  if (!context) throw new Error('useAuth debe usarse dentro de AuthProvider.')
  return context
}
