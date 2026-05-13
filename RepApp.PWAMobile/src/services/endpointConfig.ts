// ============================================================
// Endpoint Configuration Service
// Manages local/remote endpoint modes and persists to IndexedDB
// Requirements: 23.2, 23.3, 23.5
// ============================================================

import { appConfigService } from './db'
import type { AppConfig } from '../types'
import { EndpointMode } from '../types'

const DEFAULT_CONFIG: AppConfig = {
  endpointMode: EndpointMode.Remote,
  localEndpoint: 'http://localhost:5282',
  remoteEndpoint: 'https://repapp.onrender.com',
  clientVersion: '1.0.0',
}

class EndpointConfigService {
  private config: AppConfig = { ...DEFAULT_CONFIG }
  private initialized = false

  async init(): Promise<void> {
    if (this.initialized) return
    const stored = await appConfigService.getConfig()
    // Migrate stale gateway URL to the current Render endpoint
    if (stored.remoteEndpoint === 'https://gateway.repapp.example.com') {
      stored.remoteEndpoint = 'https://repapp.onrender.com'
      await appConfigService.saveConfig(stored)
    }
    this.config = stored
    this.initialized = true
  }

  getBaseUrl(): string {
    if (this.config.endpointMode === EndpointMode.Local) {
      return this.config.localEndpoint.replace(/\/$/, '')
    }
    return this.config.remoteEndpoint.replace(/\/$/, '')
  }

  getConfig(): AppConfig {
    return { ...this.config }
  }

  async setConfig(config: AppConfig): Promise<void> {
    this.config = { ...config }
    this.initialized = true  // keep in sync with saved config
    await appConfigService.saveConfig(config)
  }

  async testConnection(): Promise<boolean> {
    try {
      const url = `${this.getBaseUrl()}/api/health`
      const response = await fetch(url, { method: 'GET', signal: AbortSignal.timeout(5000) })
      return response.ok
    } catch {
      return false
    }
  }
}

export const endpointConfig = new EndpointConfigService()
