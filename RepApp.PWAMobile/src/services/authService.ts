// ============================================================
// Authentication Service
// Handles login, logout, and token management
// Requirements: 2.1, 2.2, 2.9
// ============================================================

import { authTokenService } from './db'
import { endpointConfig } from './endpointConfig'
import type { LoginRequest, LoginResponse, AuthTokens } from '../types'

const CLIENT_VERSION = '1.0.0'

export class InvalidCredentialsError extends Error {
  constructor() {
    super('Credenciales inválidas. Verificá tu email y contraseña.')
    this.name = 'InvalidCredentialsError'
  }
}

export class AuthServiceError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'AuthServiceError'
  }
}

export const authService = {
  /**
   * Authenticates the user against the Backend API.
   * On success, stores tokens in IndexedDB.
   * Throws InvalidCredentialsError on 401, AuthServiceError on other failures.
   * Requirements: 2.1, 2.2, 2.9
   */
  async login(email: string, password: string): Promise<AuthTokens> {
    await endpointConfig.init()
    const baseUrl = endpointConfig.getBaseUrl()

    const body: LoginRequest = { email, password }

    let response: Response
    try {
      response = await fetch(`${baseUrl}/api/v1/auth/login`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'X-Client-Version': CLIENT_VERSION,
        },
        body: JSON.stringify(body),
      })
    } catch {
      throw new AuthServiceError(
        'No se pudo conectar al servidor. Verificá tu conexión.',
      )
    }

    if (response.status === 401 || response.status === 400) {
      throw new InvalidCredentialsError()
    }

    if (!response.ok) {
      throw new AuthServiceError(
        `Error del servidor (${response.status}). Intentá de nuevo más tarde.`,
      )
    }

    const data = (await response.json()) as LoginResponse

    // Access token expires in 15 minutes
    const expiresAt = new Date(Date.now() + 15 * 60 * 1000).toISOString()

    // Log temporal
    console.log(data)

    const tokens: AuthTokens = {
      accessToken: data.accessToken,
      refreshToken: data.refreshToken,
      expiresAt,
      userId: data.user.id,
      userEmail: data.user.email,
      userNombre: data.user.nombre,
      userApellido: data.user.apellido,
      rolId: data.user.rolId,
      rolNombre: data.user.rolNombre,
    }

    await authTokenService.saveTokens(tokens)
    return tokens
  },

  /**
   * Logs out the user: clears IndexedDB tokens and calls the logout endpoint.
   * Requirements: 2.8
   */
  async logout(refreshToken: string): Promise<void> {
    // Clear local tokens first so the session ends even if the API call fails
    await authTokenService.clearTokens()

    try {
      await endpointConfig.init()
      const baseUrl = endpointConfig.getBaseUrl()
      await fetch(`${baseUrl}/api/v1/auth/logout`, {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          'X-Client-Version': CLIENT_VERSION,
        },
        body: JSON.stringify({ refreshToken }),
      })
    } catch {
      // Ignore network errors on logout — tokens are already cleared locally
    }
  },
}
