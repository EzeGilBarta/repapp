// ============================================================
// Login Screen
// Requirements: 2.1, 2.9
// ============================================================

import { useState, type FormEvent } from 'react'
import { useNavigate } from 'react-router-dom'
import { useAuth } from '../contexts/AuthContext'
import { InvalidCredentialsError } from '../services/authService'

export default function LoginScreen() {
  const { login } = useAuth()
  const navigate = useNavigate()

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [isLoading, setIsLoading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  async function handleSubmit(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setIsLoading(true)

    try {
      await login(email, password)
      navigate('/hojas', { replace: true })
    } catch (err) {
      if (err instanceof InvalidCredentialsError) {
        // Req 2.9 — descriptive error for invalid credentials
        setError(err.message)
      } else if (err instanceof Error) {
        setError(err.message)
      } else {
        setError('Ocurrió un error inesperado. Intentá de nuevo.')
      }
    } finally {
      setIsLoading(false)
    }
  }

  return (
    <div style={styles.container}>
      <div style={styles.card}>
        <h1 style={styles.title}>RepApp</h1>
        <p style={styles.subtitle}>Iniciá sesión para continuar</p>

        <form onSubmit={handleSubmit} noValidate style={styles.form}>
          <div style={styles.field}>
            <label htmlFor="email" style={styles.label}>
              Email
            </label>
            <input
              id="email"
              type="email"
              autoComplete="email"
              value={email}
              onChange={(e) => setEmail(e.target.value)}
              disabled={isLoading}
              required
              style={styles.input}
              placeholder="usuario@ejemplo.com"
            />
          </div>

          <div style={styles.field}>
            <label htmlFor="password" style={styles.label}>
              Contraseña
            </label>
            <input
              id="password"
              type="password"
              autoComplete="current-password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              disabled={isLoading}
              required
              style={styles.input}
              placeholder="••••••••"
            />
          </div>

          {/* Req 2.9 — error message display */}
          {error && (
            <p role="alert" style={styles.error}>
              {error}
            </p>
          )}

          <button
            type="submit"
            disabled={isLoading || !email || !password}
            style={{
              ...styles.button,
              opacity: isLoading || !email || !password ? 0.6 : 1,
              cursor: isLoading || !email || !password ? 'not-allowed' : 'pointer',
            }}
          >
            {isLoading ? 'Ingresando…' : 'Ingresar'}
          </button>

          <button
            type="button"
            onClick={() => navigate('/config')}
            disabled={isLoading}
            style={styles.secondaryButton}
          >
            Configurar conexión
          </button>
        </form>
      </div>
    </div>
  )
}

// ---- Inline styles (no external CSS dependency) ----

const styles: Record<string, React.CSSProperties> = {
  container: {
    minHeight: '100vh',
    display: 'flex',
    alignItems: 'center',
    justifyContent: 'center',
    backgroundColor: '#f5f5f5',
    padding: '1rem',
  },
  card: {
    backgroundColor: '#fff',
    borderRadius: '8px',
    boxShadow: '0 2px 8px rgba(0,0,0,0.12)',
    padding: '2rem',
    width: '100%',
    maxWidth: '360px',
  },
  title: {
    margin: '0 0 0.25rem',
    fontSize: '1.75rem',
    fontWeight: 700,
    textAlign: 'center',
    color: '#1a1a2e',
  },
  subtitle: {
    margin: '0 0 1.5rem',
    textAlign: 'center',
    color: '#666',
    fontSize: '0.9rem',
  },
  form: {
    display: 'flex',
    flexDirection: 'column',
    gap: '1rem',
  },
  field: {
    display: 'flex',
    flexDirection: 'column',
    gap: '0.25rem',
  },
  label: {
    fontSize: '0.875rem',
    fontWeight: 600,
    color: '#333',
  },
  input: {
    padding: '0.625rem 0.75rem',
    border: '1px solid #ccc',
    borderRadius: '4px',
    fontSize: '1rem',
    outline: 'none',
  },
  error: {
    margin: 0,
    padding: '0.625rem 0.75rem',
    backgroundColor: '#fff0f0',
    border: '1px solid #f5c6c6',
    borderRadius: '4px',
    color: '#c0392b',
    fontSize: '0.875rem',
  },
  button: {
    padding: '0.75rem',
    backgroundColor: '#2563eb',
    color: '#fff',
    border: 'none',
    borderRadius: '4px',
    fontSize: '1rem',
    fontWeight: 600,
    marginTop: '0.25rem',
  },
  secondaryButton: {
    padding: '0.65rem',
    backgroundColor: 'transparent',
    color: '#2563eb',
    border: '1px solid #2563eb',
    borderRadius: '4px',
    fontSize: '0.9rem',
    fontWeight: 600,
    marginTop: '0.5rem',
    cursor: 'pointer',
  },
}
