// ============================================================
// Tipos base de RepApp Mobile
// Alineados con los DTOs del backend (RepApp.Application.DTOs)
// ============================================================

// --- Enums ---

export enum EstadoHojaDeRuta {
  Pendiente = 'pendiente',
  Asignada = 'asignada',
  Descargada = 'descargada',
}

export enum SyncStatus {
  Synced = 'SYNCED',
  Conflict = 'CONFLICT',
}

export enum EndpointMode {
  Local = 'local',
  Remote = 'remote',
}

// --- Entidades de dominio ---

export interface HojaDeRutaServicio {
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
}

export interface HojaDeRuta {
  id: string
  fecha: string       // ISO date string (YYYY-MM-DD)
  tecnicoId?: string
  estado: EstadoHojaDeRuta
  servicios: HojaDeRutaServicio[]
  createdAt: string   // ISO datetime string
  updatedAt: string   // ISO datetime string
}

export interface ConflictInfo {
  field: string
  localValue: unknown
  remoteValue: unknown
}

// Versión local con metadatos de sincronización (caché en memoria)
export interface HojaDeRutaLocal extends HojaDeRuta {
  syncStatus: SyncStatus
  lastSyncedAt?: string       // ISO datetime string
  conflicts?: ConflictInfo[]  // populated when syncStatus === Conflict
}

export interface Usuario {
  id: string
  email: string
  nombre: string
  apellido: string
  rolId: string
  rolNombre: string
  activo: boolean
}

// --- Autenticación ---

export interface AuthTokens {
  accessToken: string
  refreshToken: string
  expiresAt: string
  userId: string
  userEmail: string
  userNombre: string
  userApellido: string
  rolId: string
  rolNombre: string
}

// --- Configuración de la app ---

export interface AppConfig {
  endpointMode: EndpointMode
  localEndpoint: string
  remoteEndpoint: string
  clientVersion: string
}

// --- Requests/Responses de API ---

export interface ApiError {
  message: string
  errors?: Record<string, string[]>
  statusCode: number
}

export interface LoginRequest {
  email: string
  password: string
}

export interface LoginResponse {
  accessToken: string
  refreshToken: string
  user: {
    id: string
    email: string
    nombre: string
    apellido: string
    rolId: string
    rolNombre: string
  }
}

export interface RefreshTokenRequest {
  refreshToken: string
}

export interface RefreshTokenResponse {
  accessToken: string
  refreshToken: string
}
