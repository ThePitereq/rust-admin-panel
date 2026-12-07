import { Link, useParams } from 'react-router-dom'
import { usePlayer, usePlayerInventory } from '../api/queries'
import { ErrorBox, Loading } from '../components/Feedback'
import { EventBadge, EventSummary } from '../components/EventSummary'
import {formatDateTime, formatHowLongAgo} from '../lib/format'

function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <section className="mt-6">
      <h2 className="mb-2 text-lg font-semibold">{title}</h2>
      {children}
    </section>
  )
}

export function PlayerPage() {
  const { id = '' } = useParams()
  const player = usePlayer(id)
  const inventory = usePlayerInventory(id)

  if (player.isLoading) return <Loading />
  if (player.isError || !player.data) return <ErrorBox message="No player found." />

  const p = player.data

  return (
    <div>
      <Link to="/players" className="text-sm text-slate-400 hover:text-white">
        &larr; All Players
      </Link>

      <h1 className="mt-2 text-2xl font-bold">{p.displayName}</h1>
      <p className="font-mono text-sm text-slate-400">{p.steamId}</p>
      <p className="mt-1 text-sm text-slate-500">
        First Seen: {formatDateTime(p.firstSeen)} ({formatHowLongAgo(p.firstSeen)})
      </p>
      <p className="mt-1 text-sm text-slate-500">
         Last Seen: {formatDateTime(p.lastSeen)} ({formatHowLongAgo(p.lastSeen)})
      </p>

      <Section title="Equipment">
        {inventory.isLoading && <Loading />}
        {inventory.isError && <ErrorBox />}
        {inventory.data === null && <p className="text-sm text-slate-500">No saved equipment.</p>}
        {inventory.data && (
          <>
            <p className="mb-2 text-xs text-slate-500">
              Inventory collected {formatDateTime(inventory.data.capturedAt)} ({formatHowLongAgo(inventory.data.capturedAt)})
            </p>
            <div className="overflow-x-auto rounded-lg border border-slate-800">
              <table className="w-full text-left text-sm">
                <thead className="bg-slate-950 text-slate-400">
                  <tr>
                    <th className="px-4 py-2 font-medium">Slot</th>
                    <th className="px-4 py-2 font-medium">Item</th>
                    <th className="px-4 py-2 font-medium">Amount</th>
                    <th className="px-4 py-2 font-medium">Skin</th>
                  </tr>
                </thead>
                <tbody>
                  {inventory.data.items.map((item) => (
                    <tr key={`${item.slot}-${item.itemShortname}`} className="border-t border-slate-800">
                      <td className="px-4 py-2 text-slate-400">{item.slot}</td>
                      <td className="px-4 py-2">
                        {item.itemDisplayName || item.itemShortname}
                        {item.itemText && <span className="ml-2 text-xs text-slate-500">{item.itemText}</span>}
                      </td>
                      <td className="px-4 py-2">{item.amount}</td>
                      <td className="px-4 py-2 text-slate-400">{item.itemSkin || '-'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </>
        )}
      </Section>

      <Section title="Last Events">
        {p.recentEvents.length === 0 && <p className="text-sm text-slate-500">No events.</p>}
        <ul className="space-y-2">
          {p.recentEvents.map((event) => (
            <li key={event.id} className="rounded-lg border border-slate-800 bg-slate-950 p-3">
              <div className="flex items-center gap-3 text-sm">
                <EventBadge type={event.type} />
                <span className="text-slate-500">{formatDateTime(event.occurredAt)} ({formatHowLongAgo(event.occurredAt)})</span>
              </div>
              <div className="mt-2 text-sm">
                <EventSummary type={event.type} data={event.data} />
              </div>
            </li>
          ))}
        </ul>
      </Section>
    </div>
  )
}
