// ============================================================
// Configuración Screen
// Requirements: 23.2, 23.3, 23.5, 23.6, 23.7
// ============================================================

import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { endpointConfig } from '../services/endpointConfig'
import { syncService } from '../services/syncService'
import { useAuth } from '../contexts/AuthContext'
import type { AppConfig } from '../types'
import { EndpointMode } from '../types'

// ---- Connection test result ----

type TestStatus = 'idle' | 'testing' | 'success' | 'error'

interface TestResult {
  status: TestStatus
  message: string
  suggestions?: string[]
}

// ---- Troubleshooting suggestions (Req 23.6) ----

const ERROR_SUGGESTIONS: Record<EndpointMode, string[]> = {
  [EndpointMode.Local]: [
    'Verificá que el Backend esté corriendo en la IP y puerto indicados.',
    'Comprobá que el dispositivo esté en la misma red Wi-Fi que el servidor.',
    'Revisá que el firewall del servidor permita conexiones en el puerto configurado.',
    'Asegurate de que la IP y el puerto sean correctos (ej: 192.168.1.100:5282).',
  ],
  [EndpointMode.Remote]: [
    'Verificá que tengas conexión a internet.',
    'Comprobá que el servidor en Render esté disponible.',
    'Intentá de nuevo en unos minutos (puede estar iniciando).',
  ],
}

// ---- Sub-components ----

function TestResultBanner({ result }: { result: TestResult }) {
  if (result.status === 'idle') return null

  if (result.status === 'testing') {
    return (
      <div role="status" aria-live="polite" style={styles.testBanner('info')}>
        ↻ Probando conexión…
      </div>
    )
  }

  if (result.status === 'success') {
    return (
      <div role="status" aria-live="polite" style={styles.testBanner('success')}>
        ✓ {result.message}
      </div>
    )
  }

  // error
  return (
    <div role="alert" aria-live="assertive" style={styles.testBanner('error')}>
      <p style={{ margin: '0 0 0.5rem', fontWeight: 600 }}>✗ {result.message}</p>
      {result.suggestions && result.suggestions.length > 0 && (
        <ul style={styles.suggestionList}>
          {result.suggestions.map((s, i) => (
            <li key={i}>{s}</li>
          ))}
        </ul>
      )}
    </div>
  )
}

// ---- Main screen ----

export default function ConfiguracionScreen() {
  const navigate = useNavigate()
  const { user } = useAuth()
  const [config, setConfig] = useState<AppConfig | null>(null)
  const [localEndpointInput, setLocalEndpointInput] = useState('')
  const [selectedMode, setSelectedMode] = useState<EndpointMode>(EndpointMode.Remote)
  const [testResult, setTestResult] = useState<TestResult>({ status: 'idle', message: '' })
  const [isSaving, setIsSaving] = useState(false)
  const [saveSuccess, setSaveSuccess] = useState(false)

  // Load current config on mount
  useEffect(() => {
    const current = endpointConfig.getConfig()
    setConfig(current)
    setSelectedMode(current.endpointMode)
    setLocalEndpointInput(current.localEndpoint)
  }, [])

  // Reset test result when mode or local endpoint changes
  useEffect(() => {
    setTestResult({ status: 'idle', message: '' })
  }, [selectedMode, localEndpointInput])

  // ---- Handlers ----

  async function handleTestConnection() {
    setTestResult({ status: 'testing', message: '' })

    // Build a temporary config snapshot for the test
    const testConfig: AppConfig = {
      ...endpointConfig.getConfig(),
      endpointMode: selectedMode,
      localEndpoint: localEndpointInput,
    }

    // Temporarily apply config for the test call
    const previous = endpointConfig.getConfig()
    await endpointConfig.setConfig(testConfig)

    const ok = await endpointConfig.testConnection()

    // Restore previous config (save only happens on explicit Save)
    await endpointConfig.setConfig(previous)

    if (ok) {
      setTestResult({ status: 'success', message: 'Conexión exitosa.' })
    } else {
      setTestResult({
        status: 'error',
        message: 'No se pudo conectar al servidor.',
        suggestions: ERROR_SUGGESTIONS[selectedMode],
      })
    }
  }

  async function handleSave() {
    if (!config) return
    setIsSaving(true)
    setSaveSuccess(false)

    // Req 23.7 — preserve offline data; only update endpoint config in IndexedDB
    const newConfig: AppConfig = {
      ...config,
      endpointMode: selectedMode,
      localEndpoint: localEndpointInput,
    }

    await endpointConfig.setConfig(newConfig)
    setConfig(newConfig)
    setIsSaving(false)
    setSaveSuccess(true)

    // Trigger a fresh sync with the new endpoint
    void syncService.resetAndSync(user?.id)

    // Clear success message after 3s
    setTimeout(() => setSaveSuccess(false), 3000)
  }

  if (!config) return null

  const remoteEndpoint = config.remoteEndpoint

  return (
    <div style={styles.screen}>
      {/* Header */}
      <header style={styles.header}>
        <button
          onClick={() => navigate(-1)}
          style={styles.backBtn}
          aria-label="Volver"
        >
          ← Volver
        </button>
        <h1 style={styles.title}>Configuración</h1>
      </header>

      <main style={styles.main}>
        {/* Mode selection (Req 23.2) */}
        <section style={styles.section} aria-labelledby="mode-label">
          <p id="mode-label" style={styles.sectionTitle}>Modo de conexión</p>

          <label style={styles.radioLabel}>
            <input
              type="radio"
              name="endpointMode"
              value={EndpointMode.Remote}
              checked={selectedMode === EndpointMode.Remote}
              onChange={() => setSelectedMode(EndpointMode.Remote)}
              style={styles.radioInput}
            />
            <span>
              <strong>Remoto</strong>
              <span style={styles.radioDesc}> — Conectar al servidor en la nube (Render)</span>
            </span>
          </label>

          <label style={styles.radioLabel}>
            <input
              type="radio"
              name="endpointMode"
              value={EndpointMode.Local}
              checked={selectedMode === EndpointMode.Local}
              onChange={() => setSelectedMode(EndpointMode.Local)}
              style={styles.radioInput}
            />
            <span>
              <strong>Local</strong>
              <span style={styles.radioDesc}> — Conectar directamente al servidor en la red</span>
            </span>
          </label>
        </section>

        {/* Remote endpoint (read-only, Req 23.3) */}
        {selectedMode === EndpointMode.Remote && (
          <section style={styles.section} aria-labelledby="remote-label">
            <label id="remote-label" style={styles.fieldLabel} htmlFor="remoteEndpoint">
              Endpoint remoto
            </label>
            <input
              id="remoteEndpoint"
              type="text"
              value={remoteEndpoint}
              readOnly
              style={{ ...styles.input, ...styles.inputReadOnly }}
              aria-readonly="true"
              aria-describedby="remote-hint"
            />
            <p id="remote-hint" style={styles.hint}>
              Servidor en Render. Puede tardar hasta 30 segundos si estuvo inactivo.
            </p>
          </section>
        )}

        {/* Local endpoint input (Req 23.3) */}
        {selectedMode === EndpointMode.Local && (
          <section style={styles.section} aria-labelledby="local-label">
            <label id="local-label" style={styles.fieldLabel} htmlFor="localEndpoint">
              Endpoint local (IP:puerto)
            </label>
            <input
              id="localEndpoint"
              type="text"
              value={localEndpointInput}
              onChange={(e) => setLocalEndpointInput(e.target.value)}
              placeholder="http://192.168.1.100:5282"
              style={styles.input}
              aria-describedby="local-hint"
            />
            <p id="local-hint" style={styles.hint}>
              Ingresá la dirección IP y puerto del servidor en tu red local.
            </p>
          </section>
        )}

        {/* Test connection (Req 23.5) */}
        <section style={styles.section}>
          <button
            onClick={handleTestConnection}
            disabled={testResult.status === 'testing'}
            style={styles.testBtn}
            aria-busy={testResult.status === 'testing'}
          >
            {testResult.status === 'testing' ? 'Probando…' : 'Probar conexión'}
          </button>

          <TestResultBanner result={testResult} />
        </section>

        {/* Save button */}
        <section style={styles.section}>
          <button
            onClick={handleSave}
            disabled={isSaving}
            style={styles.saveBtn}
            aria-busy={isSaving}
          >
            {isSaving ? 'Guardando…' : 'Guardar'}
          </button>

          {saveSuccess && (
            <p role="status" aria-live="polite" style={styles.saveSuccess}>
              ✓ Configuración guardada.
            </p>
          )}
        </section>
      </main>
    </div>
  )
}

// ---- Styles ----

type BannerVariant = 'info' | 'success' | 'error'

const BANNER_COLORS: Record<BannerVariant, { bg: string; color: string; border: string }> = {
  info:    { bg: '#dbeafe', color: '#1e40af', border: '#93c5fd' },
  success: { bg: '#d1fae5', color: '#065f46', border: '#6ee7b7' },
  error:   { bg: '#fff0f0', color: '#c0392b', border: '#f5c6c6' },
}

const styles = {
  screen: {
    minHeight: '100vh',
    backgroundColor: '#f5f5f5',
    display: 'flex',
    flexDirection: 'column',
  } as React.CSSProperties,

  header: {
    backgroundColor: '#1a1a2e',
    color: '#fff',
    padding: '1rem 1.25rem',
    display: 'flex',
    alignItems: 'center',
    gap: '1rem',
  } as React.CSSProperties,

  backBtn: {
    background: 'transparent',
    border: '1px solid rgba(255,255,255,0.4)',
    color: '#fff',
    borderRadius: '4px',
    padding: '0.375rem 0.75rem',
    cursor: 'pointer',
    fontSize: '0.875rem',
    flexShrink: 0,
  } as React.CSSProperties,

  title: {
    margin: 0,
    fontSize: '1.25rem',
    fontWeight: 700,
  } as React.CSSProperties,

  main: {
    flex: 1,
    padding: '1rem',
    maxWidth: '480px',
    width: '100%',
    margin: '0 auto',
    display: 'flex',
    flexDirection: 'column',
    gap: '0.25rem',
  } as React.CSSProperties,

  section: {
    backgroundColor: '#fff',
    borderRadius: '8px',
    padding: '1rem',
    boxShadow: '0 1px 3px rgba(0,0,0,0.08)',
    marginBottom: '0.75rem',
    display: 'flex',
    flexDirection: 'column',
    gap: '0.5rem',
  } as React.CSSProperties,

  sectionTitle: {
    margin: '0 0 0.25rem',
    fontWeight: 600,
    fontSize: '0.95rem',
    color: '#111',
  } as React.CSSProperties,

  radioLabel: {
    display: 'flex',
    alignItems: 'flex-start',
    gap: '0.5rem',
    cursor: 'pointer',
    fontSize: '0.9rem',
    color: '#222',
    padding: '0.25rem 0',
  } as React.CSSProperties,

  radioInput: {
    marginTop: '0.2rem',
    accentColor: '#2563eb',
    flexShrink: 0,
  } as React.CSSProperties,

  radioDesc: {
    color: '#666',
    fontWeight: 400,
  } as React.CSSProperties,

  fieldLabel: {
    fontWeight: 600,
    fontSize: '0.875rem',
    color: '#333',
  } as React.CSSProperties,

  input: {
    width: '100%',
    padding: '0.5rem 0.75rem',
    border: '1px solid #d1d5db',
    borderRadius: '4px',
    fontSize: '0.9rem',
    color: '#111',
    boxSizing: 'border-box',
    outline: 'none',
  } as React.CSSProperties,

  inputReadOnly: {
    backgroundColor: '#f3f4f6',
    color: '#6b7280',
    cursor: 'default',
  } as React.CSSProperties,

  hint: {
    margin: 0,
    fontSize: '0.78rem',
    color: '#6b7280',
  } as React.CSSProperties,

  testBtn: {
    padding: '0.5rem 1.25rem',
    backgroundColor: '#f3f4f6',
    color: '#1a1a2e',
    border: '1px solid #d1d5db',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '0.875rem',
    fontWeight: 500,
    alignSelf: 'flex-start',
  } as React.CSSProperties,

  testBanner: (variant: BannerVariant): React.CSSProperties => ({
    padding: '0.625rem 0.875rem',
    borderRadius: '4px',
    fontSize: '0.875rem',
    backgroundColor: BANNER_COLORS[variant].bg,
    color: BANNER_COLORS[variant].color,
    border: `1px solid ${BANNER_COLORS[variant].border}`,
  }),

  suggestionList: {
    margin: '0.25rem 0 0',
    paddingLeft: '1.25rem',
    fontSize: '0.82rem',
    lineHeight: 1.6,
  } as React.CSSProperties,

  saveBtn: {
    width: '100%',
    padding: '0.625rem',
    backgroundColor: '#2563eb',
    color: '#fff',
    border: 'none',
    borderRadius: '4px',
    cursor: 'pointer',
    fontSize: '0.95rem',
    fontWeight: 600,
  } as React.CSSProperties,

  saveSuccess: {
    margin: 0,
    fontSize: '0.875rem',
    color: '#065f46',
    fontWeight: 500,
    textAlign: 'center',
  } as React.CSSProperties,
}
