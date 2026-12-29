import { Navigate, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export function ProtectedRoute() {
  const { user, loading } = useAuth()
  if (loading) return <p className="p-8">Loading…</p>
  return user ? <Outlet /> : <Navigate to="/login" replace />
}

export function GuestRoute() {
  const { user, loading } = useAuth()
  if (loading) return <p className="p-8">Loading…</p>
  return user ? <Navigate to="/" replace /> : <Outlet />
}

export function RoleRoute({ roles }) {
  const { user, loading } = useAuth()
  if (loading) return <p className="p-8">Loading…</p>
  return user && roles.includes(user.role) ? <Outlet /> : <Navigate to="/" replace />
}
