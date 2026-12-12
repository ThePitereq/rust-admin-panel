import { useEffect, useRef, useState } from 'react'
import { Link, Navigate, useSearchParams } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

export function SteamCallbackPage() {
    const [params] = useSearchParams()
    const { loginWithSteamCode } = useAuth()
    const [status, setStatus] = useState<'pending' | 'done' | 'error'>('pending')
    const started = useRef(false)
    useEffect(() => {
        if (started.current) return
        started.current = true
        const code = params.get('code')
        if (!code) {
            setStatus('error')
            return
        }
        window.history.replaceState(null, '', '/auth/callback')
        loginWithSteamCode(code)
            .then(() => setStatus('done'))
            .catch(() => setStatus('error'))
    }, [params, loginWithSteamCode])
    if (status === 'done') return <Navigate to="/map" replace />
    return (
        <div className="flex min-h-screen items-center justify-center px-4">
            <div className="w-full max-w-sm space-y-4 rounded-lg border border-slate-800 bg-slate-950 p-6 text-center">
                {status === 'pending' && <p className="text-sm text-slate-400">Logging in with Steam...</p>}
                {status === 'error' && (
                    <>
                        <p className="text-sm text-red-400">Steam login failed or the link expired.</p>
                        <Link to="/login" className="text-sm text-amber-400 hover:underline">
                            Back to login
                        </Link>
                    </>
                )}
            </div>
        </div>
    )
}