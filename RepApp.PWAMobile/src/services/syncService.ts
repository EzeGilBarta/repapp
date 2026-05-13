// ============================================================
// Sync Service
// Orchestrates data fetching from the backend.
// Handles Render cold start detection, exponential backoff retry,
// and network state changes.
// ============================================================

import { hojaDeRutaService } from './hojaDeRutaService'
import { networkDetection } from './networkDetection'
import type { HojaDeRutaLocal } from '../types'

// ---- Constants ----

const BACKOFF_DELAYS_MS = [1_000, 2_000, 4_000, 8_000]
const MAX_BACKOFF_MS = 60_000
const MAX_RETRY_ATTEMPTS = 10

/**
 * Render free tier spins down after 15 min of inactivity.
 * Cold start typically takes 10–30s. We detect it by checking
 * if the request takes longer than this threshold.
 */
const COLD_START_THRESHOLD_MS = 8_000

// ---- Types ----

export type SyncState =
  | 'idle'
  | 'syncing'
  | 'warming_up'   // server cold start detected (Render free tier)
  | 'synced_ok'    // briefly emitted after a successful sync (then returns to idle)
  | 'error'
  | 'retry_exhausted'

export interface SyncResult {
  pulled: number
  conflicts: number
  errors: string[]
}

type SyncStatusCallback = (state: SyncState) => void

// ---- Helpers ----

export function backoffDelay(attempt: number): number {
  const delay = BACKOFF_DELAYS_MS[attempt] ?? MAX_BACKOFF_MS
  return Math.min(delay, MAX_BACKOFF_MS)
}

// ---- Sync Service ----

class SyncService {
  private isSyncing = false
  private retryAttempt = 0
  private retryTimer: ReturnType<typeof setTimeout> | null = null
  private warmingTimer: ReturnType<typeof setTimeout> | null = null
  private statusCallbacks: Set<SyncStatusCallback> = new Set()

  constructor() {
    networkDetection.subscribe(this.handleNetworkChange)
  }

  private handleNetworkChange = (isOnline: boolean): void => {
    if (isOnline) {
      this.retryAttempt = 0
      void this.sync()
    }
  }

  private notifyStatus(state: SyncState): void {
    this.statusCallbacks.forEach((cb) => cb(state))
  }

  subscribe(callback: SyncStatusCallback): void {
    this.statusCallbacks.add(callback)
  }

  unsubscribe(callback: SyncStatusCallback): void {
    this.statusCallbacks.delete(callback)
  }

  /**
   * Main fetch entry point.
   * Detects Render cold start and emits 'warming_up' if the request
   * takes longer than COLD_START_THRESHOLD_MS.
   */
  async sync(tecnicoId?: string): Promise<SyncResult> {
    if (!networkDetection.isOnline()) {
      return { pulled: 0, conflicts: 0, errors: ['Sin conexión'] }
    }

    if (this.isSyncing) {
      return { pulled: 0, conflicts: 0, errors: ['Sincronización en curso'] }
    }

    this.isSyncing = true
    this.notifyStatus('syncing')

    // Schedule warming_up notification if request takes too long (cold start)
    this.warmingTimer = setTimeout(() => {
      if (this.isSyncing) {
        this.notifyStatus('warming_up')
      }
    }, COLD_START_THRESHOLD_MS)

    const result: SyncResult = { pulled: 0, conflicts: 0, errors: [] }

    try {
      const hojas = tecnicoId
        ? await hojaDeRutaService.fetchHojas(tecnicoId)
        : []

      result.pulled = hojas.length
      result.conflicts = hojas.filter((h) => h.syncStatus === 'CONFLICT').length

      this.retryAttempt = 0
      this.notifyStatus('synced_ok')
      // Return to idle after 3s so the UI can show the success banner briefly
      setTimeout(() => this.notifyStatus('idle'), 3_000)
    } catch (err) {
      const message = err instanceof Error ? err.message : 'Error desconocido'
      result.errors.push(message)
      this.notifyStatus('error')
      this.scheduleRetry(tecnicoId)
    } finally {
      this.isSyncing = false
      if (this.warmingTimer !== null) {
        clearTimeout(this.warmingTimer)
        this.warmingTimer = null
      }
    }

    return result
  }

  private scheduleRetry(tecnicoId?: string): void {
    if (this.retryAttempt >= MAX_RETRY_ATTEMPTS) {
      if (this.retryTimer !== null) {
        clearTimeout(this.retryTimer)
        this.retryTimer = null
      }
      this.notifyStatus('retry_exhausted')
      return
    }

    if (this.retryTimer !== null) {
      clearTimeout(this.retryTimer)
    }

    const delay = backoffDelay(this.retryAttempt)
    this.retryAttempt++

    this.retryTimer = setTimeout(() => {
      this.retryTimer = null
      if (networkDetection.isOnline()) {
        void this.sync(tecnicoId)
      }
    }, delay)
  }

  cancelRetry(): void {
    if (this.retryTimer !== null) {
      clearTimeout(this.retryTimer)
      this.retryTimer = null
    }
  }

  /**
   * Manual retry from UI. Resets the retry counter and triggers a fresh sync.
   */
  async retryNow(tecnicoId?: string): Promise<SyncResult> {
    if (this.isSyncing) {
      return { pulled: 0, conflicts: 0, errors: ['Sincronización en curso'] }
    }
    this.cancelRetry()
    this.retryAttempt = 0
    return this.sync(tecnicoId)
  }

  /**
   * Returns cached hojas without triggering a network request.
   * Safe to call when offline.
   */
  getCachedHojas(tecnicoId: string): HojaDeRutaLocal[] {
    return hojaDeRutaService.getCachedHojas(tecnicoId)
  }

  /**
   * Cancels any pending retry, resets state to idle, and triggers a fresh sync.
   * Call this after changing endpoint configuration.
   */
  async resetAndSync(tecnicoId?: string): Promise<SyncResult> {
    this.cancelRetry()
    this.retryAttempt = 0
    this.notifyStatus('idle')
    return this.sync(tecnicoId)
  }

  destroy(): void {
    this.cancelRetry()
    if (this.warmingTimer !== null) {
      clearTimeout(this.warmingTimer)
      this.warmingTimer = null
    }
    networkDetection.unsubscribe(this.handleNetworkChange)
    this.statusCallbacks.clear()
  }
}

export const syncService = new SyncService()
