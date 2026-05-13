import { useSyncStatus } from '../hooks/useSyncStatus'
import { syncService } from '../services/syncService'

interface SyncIndicatorProps {
  tecnicoId?: string
}

export default function SyncIndicator({ tecnicoId }: SyncIndicatorProps) {
  const syncState = useSyncStatus()

  // Render nothing for idle and syncing states
  if (syncState === 'idle' || syncState === 'syncing') {
    return null
  }

  // Warming up — Render cold start detected
  if (syncState === 'warming_up') {
    return (
      <div
        style={{
          backgroundColor: '#e3f2fd',
          border: '1px solid #90caf9',
          borderRadius: 4,
          padding: '8px 12px',
          color: '#0d47a1',
          fontSize: 14,
        }}
        role="status"
      >
        Recuperando la conexión con el servidor...
      </div>
    )
  }

  // Error banner — no retry button
  if (syncState === 'error') {
    return (
      <div
        style={{
          backgroundColor: '#fff3cd',
          border: '1px solid #ffc107',
          borderRadius: 4,
          padding: '8px 12px',
          color: '#856404',
          fontSize: 14,
        }}
        role="alert"
      >
        Error de sincronización
      </div>
    )
  }

  // Retry exhausted banner — distinct style + retry button
  if (syncState === 'retry_exhausted') {
    return (
      <div
        style={{
          backgroundColor: '#f8d7da',
          border: '1px solid #f5c2c7',
          borderRadius: 4,
          padding: '8px 12px',
          color: '#842029',
          fontSize: 14,
          display: 'flex',
          alignItems: 'center',
          gap: 12,
        }}
        role="alert"
      >
        <span>Sincronización fallida. Reintentos agotados.</span>
        <button
          onClick={() => syncService.retryNow(tecnicoId)}
          style={{
            backgroundColor: '#842029',
            color: '#fff',
            border: 'none',
            borderRadius: 4,
            padding: '4px 10px',
            cursor: 'pointer',
            fontSize: 13,
          }}
        >
          Reintentar
        </button>
      </div>
    )
  }

  return null
}
