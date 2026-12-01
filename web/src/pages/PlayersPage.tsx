import { useState } from 'react'
import { Link } from 'react-router-dom'
import { usePlayers } from '../api/queries'
import { ErrorBox, Loading } from '../components/Feedback'
import { Pagination } from '../components/Pagination'
import { useDebounce } from '../hooks/useDebounce'
import {formatDateTime, formatHowLongAgo} from '../lib/format'

export function PlayersPage() {
  const [search, setSearch] = useState('')
  const [page, setPage] = useState(1)
  const debouncedSearch = useDebounce(search.trim(), 300)

  const { data, isLoading, isError, isFetching } = usePlayers(debouncedSearch, page)

  function handleSearchChange(value: string) {
    setSearch(value)
    setPage(1)
  }

  return (
    <div>
      <div className="mb-4 flex items-center gap-4">
        <h1 className="text-xl font-bold">Players</h1>
        <input
          value={search}
          onChange={(e) => handleSearchChange(e.target.value)}
          placeholder="Search by username or SteamID..."
          className="w-full max-w-sm rounded border border-slate-700 bg-slate-800 px-3 py-1.5 text-sm outline-none focus:border-amber-400"
        />
        {isFetching && <span className="text-xs text-slate-500">Refreshing...</span>}
      </div>

      {isLoading && <Loading />}
      {isError && <ErrorBox />}

      {data && (
        <>
          <div className="overflow-x-auto rounded-lg border border-slate-800">
            <table className="w-full text-left text-sm">
              <thead className="bg-slate-950 text-slate-400">
                <tr>
                  <th className="px-4 py-2 font-medium">Nick</th>
                  <th className="px-4 py-2 font-medium">SteamID</th>
                  <th className="px-4 py-2 font-medium">First Seen</th>
                  <th className="px-4 py-2 font-medium">Last Seen</th>
                </tr>
              </thead>
              <tbody>
                {data.items.map((player) => (
                  <tr key={player.id} className="border-t border-slate-800 hover:bg-slate-800/50">
                    <td className="px-4 py-2">
                      <Link to={`/players/${player.id}`} className="text-amber-400 hover:underline">
                        {player.displayName}
                      </Link>
                    </td>
                    <td className="px-4 py-2 font-mono text-slate-400">{player.steamId}</td>
                    <td className="px-4 py-2 text-slate-400">{formatDateTime(player.firstSeen)} ({formatHowLongAgo(player.firstSeen)})</td>
                    <td className="px-4 py-2 text-slate-400">{formatDateTime(player.lastSeen)} ({formatHowLongAgo(player.firstSeen)})</td>
                  </tr>
                ))}
                {data.items.length === 0 && (
                  <tr>
                    <td colSpan={4} className="px-4 py-6 text-center text-slate-500">
                      No player found.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>

          <p className="mt-2 text-xs text-slate-500">Total Players: {data.totalCount}</p>
          <Pagination page={data.page} totalPages={data.totalPages} onChange={setPage} />
        </>
      )}
    </div>
  )
}
