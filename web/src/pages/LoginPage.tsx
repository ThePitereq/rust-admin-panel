import { Navigate, useLocation, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function LoginPage() {
  const { isAuthenticated } = useAuth()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'

  const [searchParams] = useSearchParams()
  const steamError = searchParams.get('error') === 'steam'

  if (isAuthenticated) return <Navigate to={from} replace />

  return (
    <div className="flex min-h-screen items-center justify-center px-4">
      <div className="w-full max-w-sm space-y-4 rounded-lg border border-slate-800 bg-slate-950 p-6">
        <h1 className="text-xl font-bold text-amber-400">RUST Admin Panel</h1>

        {steamError && <p className="text-sm text-red-400">Steam login was cancelled or failed.</p>}

        <a
          href={`${import.meta.env.VITE_API_URL ?? ''}/api/auth/steam/login`}
          className="block w-full rounded bg-amber-500 py-2 text-center text-sm font-semibold text-slate-900 hover:bg-amber-400"
        >
          Sign in through Steam
        </a>
      </div>
    </div>
  )
}
