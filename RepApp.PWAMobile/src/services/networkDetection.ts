// ============================================================
// Network Detection Service
// Wraps navigator.onLine and window online/offline events
// Requirements: 1.1, 13.1
// ============================================================

type NetworkStatusCallback = (isOnline: boolean) => void

class NetworkDetectionService {
  private callbacks: Set<NetworkStatusCallback> = new Set()

  constructor() {
    window.addEventListener('online', this.handleOnline)
    window.addEventListener('offline', this.handleOffline)
  }

  private handleOnline = (): void => {
    this.notify(true)
  }

  private handleOffline = (): void => {
    this.notify(false)
  }

  private notify(online: boolean): void {
    this.callbacks.forEach((cb) => cb(online))
  }

  isOnline(): boolean {
    return navigator.onLine
  }

  subscribe(callback: NetworkStatusCallback): void {
    this.callbacks.add(callback)
  }

  unsubscribe(callback: NetworkStatusCallback): void {
    this.callbacks.delete(callback)
  }

  destroy(): void {
    window.removeEventListener('online', this.handleOnline)
    window.removeEventListener('offline', this.handleOffline)
    this.callbacks.clear()
  }
}

export const networkDetection = new NetworkDetectionService()
export type { NetworkStatusCallback }
