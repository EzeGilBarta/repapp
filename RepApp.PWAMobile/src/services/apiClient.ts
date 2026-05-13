// ============================================================
// API Client Service
// Handles authenticated requests with automatic token refresh
// Requirements: 2.3, 24.3
// ============================================================

import { authTokenService } from './db'
import { endpointConfig } from './endpointConfig'
import { networkDetection } from './networkDetection'

const CLIENT_VERSION = '1.0.0'

export class AuthenticationError extends Error {
  constructor(message = 'Authentication failed') {
    super(message)
    this.name = 'AuthenticationError'
  }
}

async function getAccessToken(): Promise<string | null> {
  const tokens = await authTokenService.getTokens()
  if (!tokens) return null

  const expiresAt = new Date(tokens.expiresAt)
  const isExpired = expiresAt <= new Date()

  if (!isExpired) return tokens.accessToken

  // Token expired — attempt refresh
  if (!networkDetection.isOnline()) {
    // Offline: allow operation with expired token (offline mode)
    return tokens.accessToken
  }

  // Online: try to refresh
  try {
    const baseUrl = endpointConfig.getBaseUrl()
    const response = await fetch(`${baseUrl}/api/v1/auth/refresh`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-Client-Version': CLIENT_VERSION,
      },
      body: JSON.stringify({ refreshToken: tokens.refreshToken }),
      signal: AbortSignal.timeout(10000),
    })

    if (!response.ok) {
      throw new AuthenticationError('Token refresh failed')
    }

    const data = await response.json() as { accessToken: string; refreshToken: string }
    const newExpiresAt = new Date(Date.now() + 15 * 60 * 1000).toISOString()

    await authTokenService.saveTokens({
      ...tokens,
      accessToken: data.accessToken,
      refreshToken: data.refreshToken,
      expiresAt: newExpiresAt,
    })

    return data.accessToken
  } catch (err) {
    if (err instanceof AuthenticationError) throw err
    throw new AuthenticationError('Token refresh failed')
  }
}

function buildHeaders(accessToken: string | null): Record<string, string> {
  const headers: Record<string, string> = {
    'Content-Type': 'application/json',
    'X-Client-Version': CLIENT_VERSION,
  }
  if (accessToken) {
    headers['Authorization'] = `Bearer ${accessToken}`
  }
  return headers
}

async function request<T>(
  method: string,
  path: string,
  body?: unknown,
): Promise<T> {
  await endpointConfig.init()
  const baseUrl = endpointConfig.getBaseUrl()
  const url = `${baseUrl}${path}`

  let accessToken = await getAccessToken()
  let headers = buildHeaders(accessToken)

  const makeRequest = () =>
    fetch(url, {
      method,
      headers,
      body: body !== undefined ? JSON.stringify(body) : undefined,
    })

  let response = await makeRequest()

  if (response.status === 401) {
    // Try refresh once more on 401
    if (!networkDetection.isOnline()) {
      // Offline with 401 — allow offline operation
      return null as T
    }

    const tokens = await authTokenService.getTokens()
    if (!tokens) throw new AuthenticationError()

    const baseUrl2 = endpointConfig.getBaseUrl()
    const refreshResponse = await fetch(`${baseUrl2}/api/v1/auth/refresh`, {
      method: 'POST',
      headers: {
        'Content-Type': 'application/json',
        'X-Client-Version': CLIENT_VERSION,
      },
      body: JSON.stringify({ refreshToken: tokens.refreshToken }),
    })

    if (!refreshResponse.ok) {
      throw new AuthenticationError()
    }

    const data = await refreshResponse.json() as { accessToken: string; refreshToken: string }
    const newExpiresAt = new Date(Date.now() + 15 * 60 * 1000).toISOString()

    await authTokenService.saveTokens({
      ...tokens,
      accessToken: data.accessToken,
      refreshToken: data.refreshToken,
      expiresAt: newExpiresAt,
    })

    accessToken = data.accessToken
    headers = buildHeaders(accessToken)
    response = await makeRequest()

    if (response.status === 401) {
      throw new AuthenticationError()
    }
  }

  if (!response.ok) {
    const errorText = await response.text().catch(() => response.statusText)
    throw new Error(`API error ${response.status}: ${errorText}`)
  }

  // Handle empty responses (e.g. 204 No Content)
  const contentType = response.headers.get('content-type') ?? ''
  if (!contentType.includes('application/json')) {
    return null as T
  }

  return response.json() as Promise<T>
}

export const apiClient = {
  get<T>(path: string): Promise<T> {
    return request<T>('GET', path)
  },

  post<T>(path: string, body?: unknown): Promise<T> {
    return request<T>('POST', path, body)
  },

  put<T>(path: string, body?: unknown): Promise<T> {
    return request<T>('PUT', path, body)
  },
}
