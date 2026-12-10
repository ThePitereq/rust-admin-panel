import { useState } from 'react'
import { useMapInfo, useMapMarkers } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import { CollapsiblePanel } from '../components/map/CollapsiblePanel'
import { GridLayer, MarkerLayer } from '../components/map/MapLayers'
import { gridCell } from '../components/map/mapTypes'
import type { MapMarker, WorldPoint } from '../components/map/mapTypes'
import { MapViewport } from '../components/map/MapViewport'
import { toMapMarker } from '../components/map/markerStyles'
import { mockChat, mockMapSize } from '../components/map/mockMapData'
import { formatDateTime } from '../lib/format'

const FALLBACK_MAP = '/procedural_template.jpg'

type Layer = 'monuments' | 'players' | 'sleepers' | 'plugins' | 'grid'

const layerLabels: Record<Layer, string> = {
  monuments: 'Monuments',
  players: 'Players',
  sleepers: 'Sleepers',
  plugins: 'Plugin markers',
  grid: 'Grid',
}

function isVisible(marker: MapMarker, layers: Record<Layer, boolean>) {
  if (marker.kind === 'monument') return layers.monuments
  if (marker.kind === 'player') return marker.online ? layers.players : layers.sleepers
  return layers.plugins
}

export function LiveMapPage() {
  const { isAuthenticated } = useAuth()
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [cursor, setCursor] = useState<WorldPoint | null>(null)
  const [layers, setLayers] = useState<Record<Layer, boolean>>({
    monuments: true,
    players: true,
    sleepers: false,
    plugins: true,
    grid: true,
  })

  const { data: map } = useMapInfo()
  const mapUrl = map?.imageUrl ?? ''
  const mapSize = map?.mapSize ?? mockMapSize
  const { data: markerData } = useMapMarkers()
  const markers = (markerData ?? []).map(toMapMarker).filter((m) => isVisible(m, layers))
  const cell = cursor ? gridCell(cursor, mapSize) : null

  return (
    <div className="absolute inset-0">
      <MapViewport imageUrl={mapUrl || FALLBACK_MAP} fallbackUrl={FALLBACK_MAP} mapSize={mapSize} onCursorMove={setCursor}
        onBackgroundClick={() => setSelectedId(null)}
      >
        {layers.grid && <GridLayer mapSize={mapSize} />}
        <MarkerLayer markers={markers} mapSize={mapSize} selectedId={selectedId} onSelect={setSelectedId} />
      </MapViewport>

      <h1 className="heading pointer-events-none absolute top-5 left-8 z-10 text-5xl text-white drop-shadow-[0_2px_6px_rgba(0,0,0,0.8)] sm:text-6xl">
        Live Map
      </h1>

      <CollapsiblePanel
        title="Map Settings"
        side="right"
        className="top-16 right-8 w-72 items-end"
        bodyClassName="w-72 p-4"
      >
        <ul className="space-y-2">
          {(Object.keys(layerLabels) as Layer[]).map((layer) => (
            <li key={layer}>
              <label className="flex cursor-pointer items-center gap-3 text-sm">
                <input
                  type="checkbox"
                  checked={layers[layer]}
                  onChange={(e) => setLayers((l) => ({ ...l, [layer]: e.target.checked }))}
                  className="size-4 accent-rust-red"
                />
                {layerLabels[layer]}
              </label>
            </li>
          ))}
        </ul>
        <dl className="mt-5 grid grid-cols-2 gap-y-1 border-t border-rust-600 pt-4 text-sm">
          <dt className="text-rust-muted">Map size</dt>
          <dd className="text-right">{mapSize} m</dd>
          <dt className="text-rust-muted">Cursor</dt>
          <dd className="text-right tabular-nums">
            {cell && cursor ? `${cell} (${Math.round(cursor.x)}, ${Math.round(cursor.z)})` : '—'}
          </dd>
        </dl>
      </CollapsiblePanel>

      <CollapsiblePanel title="Game Chat" side="left" className="bottom-6 left-8 w-96 max-w-[calc(100%-4rem)]" bodyClassName="flex h-56 flex-col">
        <ol className="min-h-0 flex-1 space-y-1 overflow-y-auto p-3 text-sm">
          {mockChat.map((m) => (
            <li key={m.id} title={formatDateTime(m.sentAt)}>
              <span className="font-semibold text-rust-red">{m.author}:</span> {m.text}
            </li>
          ))}
        </ol>
        <form className="mx-3 mb-3 border-t-2 border-rust-red pt-2" onSubmit={(e) => e.preventDefault()}>
          <label className="flex items-center gap-2 text-sm text-rust-muted">
            <span aria-hidden>»</span>
            <input
              disabled
              placeholder={isAuthenticated ? 'Web chat is not connected yet…' : 'Login to use web to RUST chat…'}
              className="w-full bg-transparent outline-none placeholder:text-rust-muted"
            />
          </label>
        </form>
      </CollapsiblePanel>
    </div>
  )
}
