// ============================================================
// OfflineBanner component
// Shows a sticky banner when the device is offline.
// Updates automatically on network status change.
// Requirements: 13.1
// ============================================================

import { useNetworkStatus } from '../hooks/useNetworkStatus'

export default function OfflineBanner() {
  const isOnline = useNetworkStatus()

  if (isOnline) return null

  return (
    <div
      role="status"
      aria-live="polite"
      style={styles.banner}
    >
      Sin conexión — mostrando datos locales
    </div>
  )
}

const styles: Record<string, React.CSSProperties> = {
  banner: {
    backgroundColor: '#fef3c7',
    color: '#92400e',
    textAlign: 'center',
    padding: '0.5rem 1rem',
    fontSize: '0.875rem',
    fontWeight: 500,
    borderBottom: '1px solid #fcd34d',
    position: 'sticky',
    top: 0,
    zIndex: 100,
  },
}
