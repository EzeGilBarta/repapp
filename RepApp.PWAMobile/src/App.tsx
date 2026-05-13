import { BrowserRouter, Routes, Route, Navigate } from 'react-router-dom'
import { AuthProvider, useAuth } from './contexts/AuthContext'
import LoginScreen from './screens/LoginScreen'
import HojasDeRutaScreen from './screens/HojasDeRutaScreen'
import ConfiguracionScreen from './screens/ConfiguracionScreen'
import OfflineBanner from './components/OfflineBanner'

// ---- Protected route wrapper ----
// Redirects to /login if the user is not authenticated.
// Shows nothing while the session is being restored from IndexedDB.
function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, isLoading } = useAuth()
  if (isLoading) return null
  if (!isAuthenticated) return <Navigate to="/login" replace />
  return <>{children}</>
}



function NotFoundPage() {
  return (
    <div style={{ padding: '2rem', textAlign: 'center' }}>
      <h1>404 - Página no encontrada</h1>
      <a href="/">Volver al inicio</a>
    </div>
  )
}

// ---- Root component ----
export default function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        {/* App-wide offline banner (Req 13.1) */}
        <OfflineBanner />
        <Routes>
          {/* Public */}
          <Route path="/login" element={<LoginScreen />} />

          {/* Protected */}
          <Route
            path="/hojas"
            element={
              <ProtectedRoute>
                <HojasDeRutaScreen />
              </ProtectedRoute>
            }
          />
          <Route path="/config" element={<ConfiguracionScreen />} />

          {/* Default: redirect to /hojas (ProtectedRoute will redirect to /login if needed) */}
          <Route path="/" element={<Navigate to="/hojas" replace />} />
          <Route path="*" element={<NotFoundPage />} />
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}
