import { useStats } from '../api/queries'
import { ErrorBox, Loading } from '../components/Feedback'

function StatCard({ label, value }: { label: string; value: number }) {
  return (
    <div className="rounded-lg border border-slate-800 bg-slate-950 p-5">
      <p className="text-sm text-slate-400">{label}</p>
      <p className="mt-1 text-3xl font-bold">{value.toLocaleString('pl-PL')}</p>
    </div>
  )
}

export function DashboardPage() {
  const { data, isLoading, isError } = useStats()

  if (isLoading) return <Loading />
  if (isError || !data) return <ErrorBox />

  return (
    <div>
      <h1 className="mb-4 text-xl font-bold">Dashboard</h1>
      <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <StatCard label="All Players" value={data.totalPlayers} />
        <StatCard label="Active (24H)" value={data.activePlayersLast24h} />
        <StatCard label="All Events" value={data.totalEvents} />
        <StatCard label="Events Today" value={data.eventsToday} />
      </div>
    </div>
  )
}
