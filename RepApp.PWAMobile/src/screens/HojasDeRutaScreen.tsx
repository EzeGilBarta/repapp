// ============================================================
// Hojas de Ruta Screen
// ============================================================

import { useEffect, useState, useCallback } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'
import { useNetworkStatus } from '../hooks/useNetworkStatus'
import { hojaDeRutaService } from '../services/hojaDeRutaService'
import { syncService, type SyncState } from '../services/syncService'
import type { HojaDeRutaLocal, HojaDeRutaServicio } from '../types'
import { SyncStatus } from '../types'

// ---- Helpers ----

function toISODate(date: Date): string {
  const y = date.getFullYear()
  const m = String(date.getMonth() + 1).padStart(2, '0')
  const d = String(date.getDate()).padStart(2, '0')
  return `${y}-${m}-${d}`
}

function formatFecha(isoDate: string): string {
  const [year, month, day] = isoDate.split('-')
  return `${day}/${month}/${year}`
}

function formatDisplayDate(date: Date): string {
  return date.toLocaleDateString('es-AR', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
  })
}

function isToday(date: Date): boolean {
  return toISODate(date) === toISODate(new Date())
}

function addDays(date: Date, days: number): Date {
  const d = new Date(date)
  d.setDate(d.getDate() + days)
  return d
}

// ---- Sync status banner ----

function SyncBanner({
  syncState,
  isOnline,
  hasCache,
}: {
  syncState: SyncState
  isOnline: boolean
  hasCache: boolean
}) {
  // Offline — always show local data notice
  if (!isOnline) {
    return (
      <div role="status" aria-live="polite" style={{ ...styles.banner, ...styles.bannerOffline }}>
        Sin conexión{hasCache ? ' — mostrando datos locales' : ''}
      </div>
    )
  }

  // Syncing or warming up — show progress + local data notice if we have cache
  if (syncState === 'syncing' || syncState === 'warming_up') {
    const label =
      syncState === 'warming_up'
        ? 'Recuperando la conexión con el servidor…'
        : 'Sincronizando…'
    return (
      <div role="status" aria-live="polite" style={{ ...styles.banner, ...styles.bannerSyncing }}>
        <span>{label}</span>
        {hasCache && (
          <span style={styles.bannerSub}>Mostrando datos locales mientras tanto</span>
        )}
      </div>
    )
  }

  // Sync succeeded
  if (syncState === 'synced_ok') {
    return (
      <div role="status" aria-live="polite" style={{ ...styles.banner, ...styles.bannerSuccess }}>
        ✓ Datos actualizados desde el servidor
      </div>
    )
  }

  // Error with retry in progress
  if (syncState === 'error') {
    return (
      <div role="alert" style={{ ...styles.banner, ...styles.bannerError }}>
        <span>Error de sincronización — reintentando…</span>
        {hasCache && (
          <span style={styles.bannerSub}>Mostrando datos locales</span>
        )}
      </div>
    )
  }

  // Retries exhausted
  if (syncState === 'retry_exhausted') {
    return (
      <div role="alert" style={{ ...styles.banner, ...styles.bannerExhausted }}>
        <span>No se pudo conectar al servidor.</span>
        {hasCache && (
          <span style={styles.bannerSub}>Mostrando datos locales</span>
        )}
      </div>
    )
  }

  return null
}

// ---- Sync badge on card ----

function SyncBadge({ status }: { status: SyncStatus }) {
  if (status === SyncStatus.Synced) return null
  return (
    <span style={{ ...styles.badge, backgroundColor: '#fef3c7', color: '#92400e' }}>
      ⚠ Conflicto
    </span>
  )
}

// ---- Date navigator ----

function DateNavigator({
  date,
  onPrev,
  onNext,
}: {
  date: Date
  onPrev: () => void
  onNext: () => void
}) {
  const label = isToday(date) ? 'Hoy' : formatDisplayDate(date)
  return (
    <div style={styles.dateNav}>
      <button onClick={onPrev} style={styles.navArrow} aria-label="Día anterior">‹</button>
      <div style={styles.dateCenter}>
        <span style={styles.dateLabel}>{label}</span>
        {!isToday(date) && (
          <span style={styles.dateSubLabel}>{formatFecha(toISODate(date))}</span>
        )}
      </div>
      <button onClick={onNext} style={styles.navArrow} aria-label="Día siguiente">›</button>
    </div>
  )
}

// ---- Service row ----

function ServicioRow({
  servicio,
  index,
  total,
}: {
  servicio: HojaDeRutaServicio
  index: number
  total: number
}) {
  const isLast = index === total - 1
  return (
    <div style={{ ...styles.servicioRow, borderBottom: isLast ? 'none' : '1px solid #f0f0f0' }}>
      <div style={styles.ordenBadge}>
        <span style={styles.ordenText}>{servicio.orden}</span>
      </div>
      <div style={styles.servicioContent}>
        {servicio.rangoHorario && (
          <span style={styles.rangoHorario}>{servicio.rangoHorario}</span>
        )}
        <p style={styles.clienteNombre}>{servicio.clienteNombre}</p>
        <p style={styles.servicioDetail}>
          <span style={styles.detailIcon}>📍</span>
          {servicio.clienteDireccion}
        </p>
        <p style={styles.servicioDetail}>
          <span style={styles.detailIcon}>🔧</span>
          {servicio.tipoEquipo}
          {servicio.marca && ` · ${servicio.marca}`}
          {servicio.modelo && ` ${servicio.modelo}`}
        </p>
      </div>
    </div>
  )
}

// ---- Hoja card ----

function HojaCard({ hoja }: { hoja: HojaDeRutaLocal }) {
  const sortedServicios = [...hoja.servicios].sort((a, b) => a.orden - b.orden)
  return (
    <article style={styles.card}>
      <div style={styles.cardMeta}>
        <span style={styles.serviciosCount}>
          {hoja.servicios.length} {hoja.servicios.length === 1 ? 'servicio' : 'servicios'}
        </span>
        <SyncBadge status={hoja.syncStatus} />
      </div>
      {sortedServicios.length > 0 ? (
        <div style={styles.serviciosList}>
          {sortedServicios.map((servicio, idx) => (
            <ServicioRow
              key={servicio.id}
              servicio={servicio}
              index={idx}
              total={sortedServicios.length}
            />
          ))}
        </div>
      ) : (
        <p style={styles.noServicios}>Sin servicios registrados</p>
      )}
    </article>
  )
}

// ---- Empty state ----

function EmptyState({ date }: { date: Date }) {
  const label = isToday(date) ? 'hoy' : `el ${formatFecha(toISODate(date))}`
  return (
    <div style={styles.emptyState} role="status">
      <p style={styles.emptyIcon}>📋</p>
      <p style={styles.emptyTitle}>Sin hoja asignada</p>
      <p style={styles.emptySubtitle}>No tenés tareas asignadas para {label}.</p>
    </div>
  )
}

// ---- Main screen ----

export default function HojasDeRutaScreen() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const isOnline = useNetworkStatus()

  const [selectedDate, setSelectedDate] = useState<Date>(new Date())
  const [hojas, setHojas] = useState<HojaDeRutaLocal[]>([])
  const [syncState, setSyncState] = useState<SyncState>('idle')

  // Subscribe to sync state
  useEffect(() => {
    syncService.subscribe(setSyncState)
    return () => syncService.unsubscribe(setSyncState)
  }, [])

  // Refresh local state from cache whenever sync completes
  const refreshFromCache = useCallback(() => {
    if (!user) return
    setHojas(hojaDeRutaService.getCachedHojas(user.id))
  }, [user])

  // On mount: load from IndexedDB first (instant), then sync in background
  useEffect(() => {
    if (!user) return
    void hojaDeRutaService.loadFromDb(user.id).then(refreshFromCache)
    void syncService.sync(user.id).then(refreshFromCache)
  }, [user, refreshFromCache])

  // On reconnect: trigger sync
  useEffect(() => {
    if (!isOnline || !user) return
    void syncService.sync(user.id).then(refreshFromCache)
  }, [isOnline, user, refreshFromCache])

  // Also refresh display whenever sync state returns to synced_ok
  useEffect(() => {
    if (syncState === 'synced_ok') refreshFromCache()
  }, [syncState, refreshFromCache])

  const hasCache = hojas.length > 0
  const selectedISODate = toISODate(selectedDate)
  const hojaDelDia = hojas.find((h) => h.fecha.slice(0, 10) === selectedISODate) ?? null

  // Manual retry from exhausted state
  function handleRetryNow() {
    if (!user) return
    void syncService.retryNow(user.id).then(refreshFromCache)
  }

  return (
    <div style={styles.screen}>
      {/* Header */}
      <header style={styles.header}>
        <div>
          <h1 style={styles.title}>Hojas de Ruta</h1>
          <p style={styles.subtitle}>{user?.nombre} {user?.apellido}</p>
        </div>
        <div style={styles.headerActions}>
          <button onClick={() => navigate('/config')} style={styles.iconBtn} aria-label="Configuración">⚙</button>
          <button onClick={logout} style={styles.logoutBtn} aria-label="Cerrar sesión">Salir</button>
        </div>
      </header>

      {/* Sync banner */}
      <SyncBanner syncState={syncState} isOnline={isOnline} hasCache={hasCache} />

      {/* Manual retry button when exhausted */}
      {syncState === 'retry_exhausted' && (
        <div style={styles.retryRow}>
          <button onClick={handleRetryNow} style={styles.retryBtn}>
            Reintentar conexión
          </button>
        </div>
      )}

      {/* Date navigator */}
      <DateNavigator
        date={selectedDate}
        onPrev={() => setSelectedDate((d) => addDays(d, -1))}
        onNext={() => setSelectedDate((d) => addDays(d, 1))}
      />

      {/* Content */}
      <main style={styles.main}>
        {/* First load with no cache at all */}
        {!hasCache && (syncState === 'syncing' || syncState === 'warming_up') && (
          <p style={styles.loadingText}>Cargando…</p>
        )}

        {!hasCache && syncState === 'error' && (
          <p style={styles.loadingText}>Sin datos disponibles. Esperando reconexión…</p>
        )}

        {!hasCache && syncState === 'retry_exhausted' && (
          <p style={styles.loadingText}>Sin datos disponibles.</p>
        )}

        {hasCache && !hojaDelDia && <EmptyState date={selectedDate} />}

        {hasCache && hojaDelDia && <HojaCard hoja={hojaDelDia} />}
      </main>
    </div>
  )
}

// ---- Styles ----

const styles: Record<string, React.CSSProperties> = {
  screen: {
    minHeight: '100vh',
    backgroundColor: '#f5f5f5',
    display: 'flex',
    flexDirection: 'column',
  },
  header: {
    backgroundColor: '#1a1a2e',
    color: '#fff',
    padding: '1rem 1.25rem',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
  },
  title: { margin: 0, fontSize: '1.25rem', fontWeight: 700 },
  subtitle: { margin: '0.125rem 0 0', fontSize: '0.8rem', opacity: 0.75 },
  headerActions: { display: 'flex', alignItems: 'center', gap: '0.5rem' },
  logoutBtn: {
    background: 'transparent',
    border: '1px solid rgba(255,255,255,0.4)',
    color: '#fff',
    borderRadius: '4px',
    padding: '0.375rem 0.75rem',
    cursor: 'pointer',
    fontSize: '0.875rem',
  },
  iconBtn: {
    background: 'transparent',
    border: '1px solid rgba(255,255,255,0.4)',
    color: '#fff',
    borderRadius: '4px',
    padding: '0.375rem 0.625rem',
    cursor: 'pointer',
    fontSize: '1rem',
  },

  // Banners
  banner: {
    display: 'flex',
    flexDirection: 'column',
    alignItems: 'center',
    padding: '0.5rem 1rem',
    fontSize: '0.875rem',
    fontWeight: 500,
    gap: '0.125rem',
  },
  bannerSub: { fontSize: '0.75rem', fontWeight: 400, opacity: 0.85 },
  bannerOffline: { backgroundColor: '#fef3c7', color: '#92400e', borderBottom: '1px solid #fcd34d' },
  bannerSyncing: { backgroundColor: '#dbeafe', color: '#1e40af', borderBottom: '1px solid #93c5fd' },
  bannerSuccess: { backgroundColor: '#d1fae5', color: '#065f46', borderBottom: '1px solid #6ee7b7' },
  bannerError: { backgroundColor: '#fff3cd', color: '#856404', borderBottom: '1px solid #ffc107' },
  bannerExhausted: { backgroundColor: '#f8d7da', color: '#842029', borderBottom: '1px solid #f5c2c7' },

  retryRow: { display: 'flex', justifyContent: 'center', padding: '0.5rem' },
  retryBtn: {
    padding: '0.375rem 1.25rem',
    backgroundColor: '#842029',
    color: '#fff',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '0.875rem',
    fontWeight: 500,
  },

  // Date navigator
  dateNav: {
    backgroundColor: '#fff',
    borderBottom: '1px solid #e5e7eb',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'space-between',
    padding: '0.75rem 1rem',
  },
  navArrow: {
    background: 'none',
    border: '1px solid #d1d5db',
    borderRadius: '6px',
    fontSize: '1.4rem',
    lineHeight: 1,
    padding: '0.25rem 0.75rem',
    cursor: 'pointer',
    color: '#374151',
    fontWeight: 300,
  },
  dateCenter: { display: 'flex', flexDirection: 'column', alignItems: 'center', gap: '0.1rem' },
  dateLabel: { fontSize: '1rem', fontWeight: 600, color: '#1a1a2e', textTransform: 'capitalize' },
  dateSubLabel: { fontSize: '0.75rem', color: '#6b7280' },

  // Main
  main: { flex: 1, padding: '1rem', maxWidth: '600px', width: '100%', margin: '0 auto' },
  loadingText: { textAlign: 'center', color: '#666', marginTop: '2rem' },

  // Card
  card: { backgroundColor: '#fff', borderRadius: '8px', boxShadow: '0 1px 4px rgba(0,0,0,0.1)', overflow: 'hidden' },
  cardMeta: {
    display: 'flex',
    justifyContent: 'space-between',
    alignItems: 'center',
    padding: '0.75rem 1rem',
    borderBottom: '1px solid #f0f0f0',
    backgroundColor: '#fafafa',
  },
  serviciosCount: { fontSize: '0.8rem', fontWeight: 600, color: '#6b7280', textTransform: 'uppercase', letterSpacing: '0.04em' },
  badge: { fontSize: '0.7rem', fontWeight: 600, padding: '0.125rem 0.5rem', borderRadius: '999px' },
  noServicios: { padding: '1.5rem', textAlign: 'center', color: '#9ca3af', fontSize: '0.875rem', margin: 0 },

  // Services
  serviciosList: { display: 'flex', flexDirection: 'column' },
  servicioRow: { display: 'flex', alignItems: 'flex-start', gap: '0.75rem', padding: '0.875rem 1rem' },
  ordenBadge: {
    minWidth: '1.75rem',
    height: '1.75rem',
    borderRadius: '50%',
    backgroundColor: '#1a1a2e',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    flexShrink: 0,
    marginTop: '0.1rem',
  },
  ordenText: { fontSize: '0.75rem', fontWeight: 700, color: '#fff' },
  servicioContent: { flex: 1, display: 'flex', flexDirection: 'column', gap: '0.2rem' },
  rangoHorario: { fontSize: '0.72rem', fontWeight: 600, color: '#2563eb', textTransform: 'uppercase', letterSpacing: '0.05em', marginBottom: '0.1rem' },
  clienteNombre: { margin: 0, fontWeight: 600, fontSize: '0.95rem', color: '#111' },
  servicioDetail: { margin: 0, fontSize: '0.82rem', color: '#555', display: 'flex', alignItems: 'flex-start', gap: '0.25rem' },
  detailIcon: { fontSize: '0.75rem', marginTop: '0.05rem', flexShrink: 0 },

  // Empty state
  emptyState: { textAlign: 'center', marginTop: '4rem', color: '#666' },
  emptyIcon: { fontSize: '3rem', margin: '0 0 0.5rem' },
  emptyTitle: { margin: '0 0 0.25rem', fontSize: '1.1rem', fontWeight: 600, color: '#333' },
  emptySubtitle: { margin: 0, fontSize: '0.875rem' },
}
