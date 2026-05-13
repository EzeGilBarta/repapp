import { useEffect, useState } from 'react'
import { syncService } from '../services/syncService'
import type { SyncState } from '../services/syncService'

export function useSyncStatus(): SyncState {
  const [state, setState] = useState<SyncState>('idle')

  useEffect(() => {
    const handler = (s: SyncState) => setState(s)
    syncService.subscribe(handler)
    return () => syncService.unsubscribe(handler)
  }, [])

  return state
}
