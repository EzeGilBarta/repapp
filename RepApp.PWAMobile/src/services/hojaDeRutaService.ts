// ============================================================
// Hoja de Ruta Service
// - On fetch: pulls from API, detects conflicts, persists to IndexedDB,
//   updates in-memory cache.
// - On load (offline/cold start): reads from IndexedDB into memory cache.
// ============================================================

import { apiClient } from './apiClient'
import { hojaDeRutaDbService } from './db'
import type { HojaDeRuta, HojaDeRutaLocal, HojaDeRutaServicio, ConflictInfo } from '../types'
import { SyncStatus, EstadoHojaDeRuta } from '../types'

interface HojaDeRutaDto {
  id: string
  fecha: string
  tecnicoId?: string
  estado: string
  servicios: Array<{
    id: string
    orden: number
    clienteNombre: string
    clienteDireccion: string
    clienteTelefono?: string
    rangoHorario?: string
    tipoEquipo: string
    marca?: string
    modelo?: string
    enGarantia: boolean
    defectoManifestado?: string
  }>
  createdAt: string
  updatedAt: string
}

// ---- Date range helpers ----

const SYNC_RANGE_DAYS = 7

function toISODate(date: Date): string {
  return date.toISOString().slice(0, 10)
}

function getDateRange(): { fechaMin: string; fechaMax: string } {
  const today = new Date()
  const min = new Date(today)
  min.setDate(today.getDate() - SYNC_RANGE_DAYS)
  const max = new Date(today)
  max.setDate(today.getDate() + SYNC_RANGE_DAYS)
  return { fechaMin: toISODate(min), fechaMax: toISODate(max) }
}

// ---- In-memory cache (keyed by tecnicoId) ----
const cache = new Map<string, HojaDeRutaLocal[]>()

function dtoToLocal(dto: HojaDeRutaDto): HojaDeRutaLocal {
  return {
    id: dto.id,
    fecha: dto.fecha,
    tecnicoId: dto.tecnicoId,
    estado: dto.estado as EstadoHojaDeRuta,
    servicios: dto.servicios as HojaDeRutaServicio[],
    createdAt: dto.createdAt,
    updatedAt: dto.updatedAt,
    syncStatus: SyncStatus.Synced,
    lastSyncedAt: new Date().toISOString(),
  }
}

function detectConflicts(cached: HojaDeRutaLocal, dto: HojaDeRutaDto): ConflictInfo[] {
  if (cached.updatedAt === dto.updatedAt) return []

  const conflicts: ConflictInfo[] = []

  if (cached.estado !== dto.estado) {
    conflicts.push({ field: 'estado', localValue: cached.estado, remoteValue: dto.estado })
  }
  if (cached.fecha !== dto.fecha) {
    conflicts.push({ field: 'fecha', localValue: cached.fecha, remoteValue: dto.fecha })
  }
  if (cached.tecnicoId !== dto.tecnicoId) {
    conflicts.push({ field: 'tecnicoId', localValue: cached.tecnicoId, remoteValue: dto.tecnicoId })
  }

  return conflicts
}

export const hojaDeRutaService = {
  /**
   * Loads hojas from IndexedDB into the in-memory cache.
   * Call this on app start / before first render so the UI has data immediately.
   */
  async loadFromDb(tecnicoId: string): Promise<HojaDeRutaLocal[]> {
    const stored = await hojaDeRutaDbService.getHojasByTecnico(tecnicoId)
    if (stored.length > 0) {
      cache.set(tecnicoId, stored)
    }
    return stored
  },

  /**
   * Fetches hojas from the API.
   * Detects conflicts against the current cache, persists to IndexedDB,
   * and updates the in-memory cache. Server always wins.
   */
  async fetchHojas(tecnicoId: string): Promise<HojaDeRutaLocal[]> {
    const { fechaMin, fechaMax } = getDateRange()

    const dtos = await apiClient.get<HojaDeRutaDto[]>(
      `/api/v1/hojas-ruta?tecnicoId=${tecnicoId}&fechaDesde=${fechaMin}&fechaHasta=${fechaMax}`,
    )

    const existing = cache.get(tecnicoId) ?? []
    const existingById = new Map(existing.map((h) => [h.id, h]))

    const updated: HojaDeRutaLocal[] = dtos.map((dto) => {
      const local = dtoToLocal(dto)
      const prev = existingById.get(dto.id)

      if (prev) {
        const conflicts = detectConflicts(prev, dto)
        if (conflicts.length > 0) {
          local.syncStatus = SyncStatus.Conflict
          local.conflicts = conflicts
        }
      }

      return local
    })

    // Persist to IndexedDB, update memory cache, clean up obsolete records
    await hojaDeRutaDbService.saveHojas(updated)
    await hojaDeRutaDbService.deleteHojasOutsideRange(fechaMin, fechaMax)
    cache.set(tecnicoId, updated)

    return updated
  },

  /**
   * Returns the current in-memory cache for a técnico.
   * Synchronous — safe to call during render.
   */
  getCachedHojas(tecnicoId: string): HojaDeRutaLocal[] {
    return cache.get(tecnicoId) ?? []
  },

  /**
   * Returns a single hoja from the in-memory cache.
   */
  getCachedHoja(id: string): HojaDeRutaLocal | undefined {
    for (const hojas of cache.values()) {
      const found = hojas.find((h) => h.id === id)
      if (found) return found
    }
    return undefined
  },

  /**
   * Clears in-memory cache (call on logout).
   * Does NOT clear IndexedDB — data persists for next session.
   */
  clearCache(): void {
    cache.clear()
  },
}

export type { HojaDeRuta, HojaDeRutaLocal }
