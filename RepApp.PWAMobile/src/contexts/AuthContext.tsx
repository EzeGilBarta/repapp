// ============================================================
// Authentication Context
// Provides auth state and actions to the component tree.
// Requirements: 2.3, 2.5, 2.8
// ============================================================

import {
  createContext,
  useContext,
  useEffect,
  useState,
  useCallback,
  type ReactNode,
} from 'react'
import { authTokenService } from '../services/db'
import { authService } from '../services/authService'
import type { AuthTokens } from '../types'

// ---- Types ----

export interface AuthUser {
  id: string
  email: string
  nombre: string
  apellido: string
  rolId: string
  rolNombre: string
}

interface AuthContextValue {
  user: AuthUser | null
  isAuthenticated: boolean
  isLoading: boolean
  login: (email: string, password: string) => Promise<void>
  logout: () => Promise<void>
}

// ---- Context ----

const AuthContext = createContext<AuthContextValue | null>(null)

// ---- Provider ----

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  // On mount: restore session from IndexedDB if tokens are present
  // Requirements: 2.8 — maintain session until explicit logout or refresh token expiry
  useEffect(() => {
    async function restoreSession() {
      try {
        const tokens = await authTokenService.getTokens()
        if (tokens) {
          setUser(tokensToUser(tokens))
        }
      } catch {
        // If we can't read tokens, start unauthenticated
      } finally {
        setIsLoading(false)
      }
    }
    void restoreSession()
  }, [])

  const login = useCallback(async (email: string, password: string) => {
    const tokens = await authService.login(email, password)
    setUser(tokensToUser(tokens))
  }, [])

  const logout = useCallback(async () => {
    try {
      const tokens = await authTokenService.getTokens()
      const refreshToken = tokens?.refreshToken ?? ''
      await authService.logout(refreshToken)
    } finally {
      setUser(null)
    }
  }, [])

  return (
    <AuthContext.Provider
      value={{
        user,
        isAuthenticated: user !== null,
        isLoading,
        login,
        logout,
      }}
    >
      {children}
    </AuthContext.Provider>
  )
}

// ---- Hook ----

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext)
  if (!ctx) {
    throw new Error('useAuth must be used inside <AuthProvider>')
  }
  return ctx
}

// ---- Helpers ----

function tokensToUser(tokens: AuthTokens): AuthUser {
  return {
    id: tokens.userId,
    email: tokens.userEmail,
    nombre: tokens.userNombre,
    apellido: tokens.userApellido,
    rolId: tokens.rolId,
    rolNombre: tokens.rolNombre,
  }
}
