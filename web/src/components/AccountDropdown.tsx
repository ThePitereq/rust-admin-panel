import { useEffect, useRef } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { useAccount } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import { DEFAULT_AVATAR } from './map/MapLayers'

export function AccountDropdown({ onClose, onDelete }: { onClose: () => void; onDelete: () => void }) {
  const { data, isError } = useAccount(true)
  const { logout } = useAuth()
  const queryClient = useQueryClient()
  const panel = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const onPointerDown = (event: PointerEvent) => {
      if (!panel.current?.parentElement?.contains(event.target as Node)) onClose()
    }
    document.addEventListener('pointerdown', onPointerDown, true)
    return () => document.removeEventListener('pointerdown', onPointerDown, true)
  }, [onClose])

  function signOut() {
    logout()
    queryClient.clear()
    onClose()
  }

  return (
    <div ref={panel} className="border-y-2 border-rust-red bg-rust-black/85 p-4 shadow-xl backdrop-blur-sm md:absolute md:top-full md:right-0 md:z-50 md:mt-2.5 md:w-72 md:border-x-2">
        {isError && <p className="mb-4 text-red-400">Can't load account details.</p>}
        {!data && !isError && <p className="mb-4 text-rust-muted">Loading...</p>}
        {data && (
          <div className="mb-5 flex items-center gap-4">
            <img
              src={data.avatarUrl ?? DEFAULT_AVATAR}
              onError={(e) => (e.currentTarget.src = DEFAULT_AVATAR)}
              alt=""
              className="size-16 shrink-0 border-2 border-rust-red object-cover"
            />
            <div className="min-w-0">
              <p className="heading truncate text-2xl text-white">{data.displayName ?? 'Unknown player'}</p>
              <p className="font-mono text-sm text-rust-muted">{data.steamId}</p>
            </div>
          </div>
        )}
        <button
          type="button"
          onClick={signOut}
          className="heading w-full cursor-pointer bg-rust-red py-1.5 text-xl text-white hover:brightness-110"
        >
          Log out
        </button>
        <button type="button" onClick={onDelete} className="mt-3 w-full cursor-pointer text-sm text-rust-muted hover:text-rust-red">
          Delete account
        </button>
    </div>
  )
}
