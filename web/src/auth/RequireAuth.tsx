import { Navigate, Outlet, useLocation } from 'react-router-dom'
import { AccountMenu } from '../components/AccountMenu'
import { useAuth } from './useAuth'

export function RequireAuth() {
    const { isAuthenticated, role } = useAuth()
    const location = useLocation()

    if (!isAuthenticated) return <Navigate to="/login" replace state={{ from: location.pathname }} />
    if (role !== 'Admin') return (
        <div className="min-h-screen">
            <header className="border-b border-slate-800 bg-slate-950">
                <div className="mx-auto flex max-w-6xl items-center gap-4 px-4 py-3">
                    <span className="font-bold tracking-wide text-amber-400">RUST Admin Panel</span>
                    <AccountMenu />
                </div>
            </header>
            <main className="mx-auto max-w-6xl px-4 py-6 text-sm text-slate-400">
                The player portal is not available yet.
            </main>
        </div>
    )
    return <Outlet />
}
