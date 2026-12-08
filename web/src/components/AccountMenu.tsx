import { useEffect, useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router-dom'
import { useAccount, useDeleteAccount } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import {formatDateTime, formatHowLongAgo} from '../lib/format'

export function AccountMenu() {
    const [open, setOpen] = useState(false)
    const containerRef = useRef<HTMLDivElement>(null)
    const { logout } = useAuth()
    const navigate = useNavigate()
    const queryClient = useQueryClient()
    const account = useAccount(open)
    const deleteAccount = useDeleteAccount()

    useEffect(() => {
        if (!open) return
        function onMouseDown(event: MouseEvent) {
            if (!containerRef.current?.contains(event.target as Node)) setOpen(false)
        }
        function onKeyDown(event: KeyboardEvent) {
            if (event.key === 'Escape') setOpen(false)
        }
        document.addEventListener('mousedown', onMouseDown)
        document.addEventListener('keydown', onKeyDown)
        return () => {
            document.removeEventListener('mousedown', onMouseDown)
            document.removeEventListener('keydown', onKeyDown)
        }
    }, [open])

    function signOut() {
        logout()
        queryClient.clear()
        navigate('/login')
    }

    async function handleDelete() {
        const confirmed = window.confirm(
            'Delete your account and all stored data about you?\n\n' +
            'This cannot be undone. If you keep playing on the server, new data will be collected again.',
        )
        if (!confirmed) return
        deleteAccount.mutate(undefined, { onSuccess: signOut })
    }

    return (
        <div ref={containerRef} className="relative ml-auto">
            <button
                onClick={() => setOpen((v) => !v)}
                aria-expanded={open}
                aria-haspopup="dialog"
                className="rounded px-3 py-1.5 text-sm text-slate-300 hover:bg-slate-800"
            >
                Account
            </button>

            {open && (
                <div
                    role="dialog"
                    aria-label="Account"
                    className="absolute right-0 z-20 mt-2 w-72 space-y-3 rounded-lg border border-slate-800 bg-slate-950 p-4 text-sm shadow-lg"
                >
                    {account.isLoading && <p className="text-slate-400">Loading...</p>}
                    {account.isError && <p className="text-red-400">Can't load account details.</p>}

                    {account.data && (
                        <dl className="space-y-2">
                            <div>
                                <dt className="text-xs text-slate-500">SteamID</dt>
                                <dd className="font-mono text-slate-200">{account.data.steamId}</dd>
                            </div>
                            <div>
                                <dt className="text-xs text-slate-500">Role</dt>
                                <dd className="text-slate-200">{account.data.role}</dd>
                            </div>
                            <div>
                                <dt className="text-xs text-slate-500">Account created</dt>
                                <dd className="text-slate-200">{formatDateTime(account.data.createdAt)} ({formatHowLongAgo(account.data.createdAt)})</dd>
                            </div>
                        </dl>
                    )}

                    <div className="space-y-2 border-t border-slate-800 pt-3">
                        <button
                            onClick={signOut}
                            className="w-full rounded border border-slate-700 bg-slate-800 py-1.5 text-slate-100 hover:bg-slate-700"
                        >
                            Log out
                        </button>
                        <button
                            onClick={handleDelete}
                            disabled={deleteAccount.isPending}
                            className="w-full rounded border border-red-900 py-1.5 text-red-400 hover:bg-red-950 disabled:opacity-60"
                        >
                            {deleteAccount.isPending ? 'Deleting...' : 'Delete account'}
                        </button>
                        {deleteAccount.isError && <p className="text-xs text-red-400">Couldn't delete the account. Try again.</p>}
                    </div>
                </div>
            )}
        </div>
    )
}