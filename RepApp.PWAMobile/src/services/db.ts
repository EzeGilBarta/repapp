import { openDB, type IDBPDatabase } from 'idb'
import type { HojaDeRutaLocal, AuthTokens, AppConfig } from '../types'
import { EndpointMode } from '../types'

// ============================================================
// IndexedDB schema & initialization
// Stores: hojas de ruta, auth tokens, app config.
// ============================================================

const DB_NAME = 'repapp-mobile'
const DB_VERSION = 3

export const STORE_HOJAS = 'hojas_de_ruta'
export const STORE_AUTH = 'auth_tokens'
export const STORE_CONFIG = 'app_config'

let dbPromise: Promise<IDBPDatabase> | null = null

export function getDB(): Promise<IDBPDatabase> {
  if (!dbPromise) {
    dbPromise = openDB(DB_NAME, DB_VERSION, {
      upgrade(db) {
        // v1/v2 → v3: ensure hojas store exists with correct schema
        if (db.objectStoreNames.contains(STORE_HOJAS)) {
          db.deleteObjectStore(STORE_HOJAS)
        }

        const hojaStore = db.createObjectStore(STORE_HOJAS, { keyPath: 'id' })
        hojaStore.createIndex('by_tecnicoId', 'tecnicoId', { unique: false })

        if (!db.objectStoreNames.contains(STORE_AUTH)) {
          db.createObjectStore(STORE_AUTH, { keyPath: 'id' })
        }

        if (!db.objectStoreNames.contains(STORE_CONFIG)) {
          db.createObjectStore(STORE_CONFIG, { keyPath: 'id' })
        }
      },
    })
  }
  return dbPromise
}

// ============================================================
// Hojas de Ruta
// ============================================================

export const hojaDeRutaDbService = {
  async saveHoja(hoja: HojaDeRutaLocal): Promise<void> {
    const db = await getDB()
    await db.put(STORE_HOJAS, hoja)
  },

  async saveHojas(hojas: HojaDeRutaLocal[]): Promise<void> {
    const db = await getDB()
    const tx = db.transaction(STORE_HOJAS, 'readwrite')
    await Promise.all([...hojas.map((h) => tx.store.put(h)), tx.done])
  },

  async getHoja(id: string): Promise<HojaDeRutaLocal | undefined> {
    const db = await getDB()
    return db.get(STORE_HOJAS, id)
  },

  async getHojasByTecnico(tecnicoId: string): Promise<HojaDeRutaLocal[]> {
    const db = await getDB()
    return db.getAllFromIndex(STORE_HOJAS, 'by_tecnicoId', tecnicoId)
  },

  async clearHojasByTecnico(tecnicoId: string): Promise<void> {
    const db = await getDB()
    const hojas = await db.getAllFromIndex(STORE_HOJAS, 'by_tecnicoId', tecnicoId)
    const tx = db.transaction(STORE_HOJAS, 'readwrite')
    await Promise.all([...hojas.map((h) => tx.store.delete(h.id)), tx.done])
  },

  async deleteHojasOutsideRange(fechaMin: string, fechaMax: string): Promise<void> {
    const db = await getDB()
    const all = await db.getAll(STORE_HOJAS)
    const toDelete = all.filter((h) => {
      const fecha = h.fecha.slice(0, 10)
      return fecha < fechaMin || fecha > fechaMax
    })
    if (toDelete.length === 0) return
    const tx = db.transaction(STORE_HOJAS, 'readwrite')
    await Promise.all([...toDelete.map((h) => tx.store.delete(h.id)), tx.done])
  },
}

// ============================================================
// Auth tokens
// ============================================================

const AUTH_KEY = 'current'

export const authTokenService = {
  async saveTokens(tokens: AuthTokens): Promise<void> {
    const db = await getDB()
    await db.put(STORE_AUTH, { id: AUTH_KEY, ...tokens })
  },

  async getTokens(): Promise<AuthTokens | undefined> {
    const db = await getDB()
    const record = await db.get(STORE_AUTH, AUTH_KEY)
    if (!record) return undefined
    // eslint-disable-next-line @typescript-eslint/no-unused-vars
    const { id: _id, ...tokens } = record as AuthTokens & { id: string }
    return tokens as AuthTokens
  },

  async clearTokens(): Promise<void> {
    const db = await getDB()
    await db.delete(STORE_AUTH, AUTH_KEY)
  },
}

// ============================================================
// App configuration
// ============================================================

const CONFIG_KEY = 'config'

const DEFAULT_CONFIG: AppConfig = {
  endpointMode: EndpointMode.Remote,
  localEndpoint: 'http://192.168.1.100:5282',
  remoteEndpoint: 'https://repapp.onrender.com',
  clientVersion: '1.0.0',
}

export const appConfigService = {
  async saveConfig(config: AppConfig): Promise<void> {
    const db = await getDB()
    await db.put(STORE_CONFIG, { id: CONFIG_KEY, ...config })
  },

  async getConfig(): Promise<AppConfig> {
    const db = await getDB()
    const record = await db.get(STORE_CONFIG, CONFIG_KEY)
    if (!record) return { ...DEFAULT_CONFIG }
    // eslint-disable-next-line @typescript-eslint/no-unused-vars
    const { id: _id, ...config } = record as AppConfig & { id: string }
    return config as AppConfig
  },
}

export type { HojaDeRutaLocal, AuthTokens, AppConfig }
export { EndpointMode }
