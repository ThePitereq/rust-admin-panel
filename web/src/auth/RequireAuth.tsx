import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from './useAuth'

export function RequireAuth() {
  const { isAuthenticated, role, logout } = useAuth()
  const location = useLocation()
  
  if (!isAuthenticated) return <Navigate to="/login" replace state={{ from: location.pathname }} />
  if (role !== 'Admin') return (
      <div className="p-6 space-y-2 text-sm text-slate-400">
        <p>The player portal is not available yet.</p>
        <button onClick={logout} className="text-amber-400 hover:underline">Log out</button>
      </div>
  )
  return <Outlet />
}
