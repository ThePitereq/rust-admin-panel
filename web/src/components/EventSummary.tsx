function asRecord(value: unknown): Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
    ? (value as Record<string, unknown>)
    : {}
}

const badgeColors: Record<string, string> = {
  Connected: 'bg-emerald-900 text-emerald-300',
  Disconnected: 'bg-slate-700 text-slate-300',
  Kill: 'bg-red-900 text-red-300',
  Death: 'bg-orange-900 text-orange-300',
  Built: 'bg-sky-900 text-sky-300',
}

export function EventBadge({ type }: { type: string }) {
  const color = badgeColors[type] ?? 'bg-purple-900 text-purple-300'
  return <span className={`rounded px-2 py-0.5 text-xs font-semibold ${color}`}>{type}</span>
}

function RawJson({ data }: { data: unknown }) {
  return (
    <pre className="overflow-x-auto rounded bg-slate-950 p-2 text-xs text-slate-400">
      {JSON.stringify(data, null, 2)}
    </pre>
  )
}

export function EventSummary({ type, data }: { type: string; data: unknown }) {
  const d = asRecord(data)

  switch (type) {
    case 'Kill': {
      const victim = d.victim !== undefined ? String(d.victim) : null
      const weapon = d.weapon !== undefined ? String(d.weapon) : null
      const distance = typeof d.distance === 'number' ? d.distance : null
      if (victim === null && weapon === null) return <RawJson data={data} />
      return (
        <span>
          Killed player <b>{victim ?? '?'}</b>
          {weapon && <> with <b>{weapon}</b></>}
          {distance !== null && <> from {distance.toFixed(1)}m</>}
        </span>
      )
    }
    case 'Connected':
      return <span>Connected {d.ip !== undefined && <> from IP <b>{String(d.ip)}</b></>}</span>
    case 'Disconnected':
      return <span>Disconnected {d.reason !== undefined && <> (Reason: {String(d.reason)})</>}</span>
    default:
      return <RawJson data={data} />
  }
}
