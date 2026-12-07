import { useState } from 'react'
import type { FormEvent } from 'react'
import axios from 'axios'
import { Navigate, useLocation, useNavigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function LoginPage() {
  const { isAuthenticated, login } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'

  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(false)
  
  const [searchParams] = useSearchParams()
  const steamError = searchParams.get('error') === 'steam'

  if (isAuthenticated) return <Navigate to={from} replace />

  async function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setError(null)
    setLoading(true)
    try {
      await login(username, password)
      navigate(from, { replace: true })
    } catch (err) {
      if (axios.isAxiosError(err) && err.response?.status === 401) {
        setError('Incorrect credentials.')
      } else {
        setError('Can\'t reach server. Try again.')
      }
    } finally {
      setLoading(false)
    }
  }

  const inputClass = 'w-full rounded border border-slate-700 bg-slate-800 px-3 py-2 text-sm outline-none focus:border-amber-400'

  return (
    <div className="flex min-h-screen items-center justify-center px-4">
      <form
        onSubmit={handleSubmit}
        className="w-full max-w-sm space-y-4 rounded-lg border border-slate-800 bg-slate-950 p-6"
      >
        <h1 className="text-xl font-bold text-amber-400">RUST Admin Panel</h1>

        <label className="block space-y-1 text-sm">
          <span className="text-slate-400">Login</span>
          <input
            className={inputClass}
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            autoComplete="username"
            required
          />
        </label>

        <label className="block space-y-1 text-sm">
          <span className="text-slate-400">Hasło</span>
          <input
            className={inputClass}
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="current-password"
            required
          />
        </label>

        {error && <p className="text-sm text-red-400">{error}</p>}

        <button
          type="submit"
          disabled={loading}
          className="w-full rounded bg-amber-500 py-2 text-sm font-semibold text-slate-900 hover:bg-amber-400 disabled:opacity-60"
        >
          {loading ? 'Logging in...' : 'Login'}
        </button>
        
        {steamError && <p className="text-sm text-red-400">Steam login was cancelled or failed.</p>}

        <div className="flex items-center gap-3 text-xs text-slate-500">
          <span className="h-px flex-1 bg-slate-800" />
          or
          <span className="h-px flex-1 bg-slate-800" />
        </div>

        <a
            href={`${import.meta.env.VITE_API_URL ?? ''}/api/auth/steam/login`}
            className="block w-full rounded border border-slate-700 bg-slate-800 py-2 text-center text-sm font-semibold text-slate-100 hover:bg-slate-700"
        >
          Sign in through Steam
        </a>
        
      </form>
    </div>
  )
}
