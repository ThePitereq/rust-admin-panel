import { useState } from 'react'
import { useServerPlayers } from '../../api/queries'
import type { ServerPlayer } from '../../api/types'
import { formatHowLongAgo } from '../../lib/format'
import { DEFAULT_AVATAR } from './MapLayers'

function Row({ player, note }: { player: ServerPlayer; note?: string }) {
  return (
    <li className="flex items-center gap-2.5">
      <img
        src={player.avatarUrl ?? DEFAULT_AVATAR}
        onError={(e) => (e.currentTarget.src = DEFAULT_AVATAR)}
        alt=""
        className="size-7 shrink-0 object-cover"
      />
      <span className="min-w-0 flex-1 truncate">{player.name}</span>
      {note && <span className="shrink-0 text-xs text-rust-muted">{note}</span>}
    </li>
  )
}

function Heading({ text, count }: { text: string; count: number }) {
  return (
    <h3 className="heading mt-3 mb-1.5 text-xl leading-none text-rust-text">
      {text} <span className="text-rust-muted">({count})</span>
    </h3>
  )
}

export function PlayerList({ adminMode }: { adminMode: boolean }) {
  const { data, isError } = useServerPlayers(adminMode)
  const [search, setSearch] = useState('')

  if (isError) return <p className="text-red-400">Can't load the player list.</p>
  if (!data) return <p className="text-rust-muted">Loading...</p>

  const term = search.trim().toLowerCase()
  const matches = (p: ServerPlayer) => !term || p.name.toLowerCase().includes(term) || p.steamId.includes(term)
  const online = data.online.filter(matches)
  const sleepers = data.sleepers?.filter(matches)

  return (
    <>
      <input
        type="search"
        value={search}
        onChange={(e) => setSearch(e.target.value)}
        placeholder="Search by name or SteamID"
        className="w-full shrink-0 border border-rust-600 bg-rust-black/60 px-2 py-1.5 outline-none focus:border-rust-red"
      />
      <div className="chat-scroll min-h-0 overflow-y-auto">
        <Heading text="Online" count={online.length} />
        <ul className="space-y-1.5">
          {online.map((p) => (
            <Row key={p.steamId} player={p} />
          ))}
        </ul>
        {sleepers && (
          <>
            <Heading text="Sleepers" count={sleepers.length} />
            <ul className="space-y-1.5">
              {sleepers.map((p) => (
                <Row key={p.steamId} player={p} note={p.lastOnline ? formatHowLongAgo(p.lastOnline) : 'unknown'} />
              ))}
            </ul>
          </>
        )}
      </div>
    </>
  )
}
