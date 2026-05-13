// ============================================================
// useNetworkStatus hook
// Reactive wrapper around networkDetection service.
// Requirements: 13.1
// ============================================================

import { useEffect, useState } from 'react'
import { networkDetection } from '../services/networkDetection'

export function useNetworkStatus(): boolean {
  const [isOnline, setIsOnline] = useState(networkDetection.isOnline())

  useEffect(() => {
    const handler = (online: boolean) => setIsOnline(online)
    networkDetection.subscribe(handler)
    return () => networkDetection.unsubscribe(handler)
  }, [])

  return isOnline
}
