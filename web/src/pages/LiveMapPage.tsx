import { useState } from 'react'
import { useAccount, useMapInfo, useMapMarkers } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import { CollapsiblePanel } from '../components/map/CollapsiblePanel'
import { GameChat } from '../components/map/GameChat'
import { InventoryModal } from '../components/map/InventoryModal'
import { GridLayer, MarkerLayer } from '../components/map/MapLayers'
import { gridCell } from '../components/map/mapTypes'
import type { MapMarker, WorldPoint } from '../components/map/mapTypes'
import { MapViewport } from '../components/map/MapViewport'
import { PlayerList } from '../components/map/PlayerList'
import { toMapMarker } from '../components/map/markerStyles'
import { mockMapSize } from '../components/map/mockMapData'
import { useAdminMode } from '../hooks/useAdminMode'

const FALLBACK_MAP = '/procedural_template.jpg'

type Layer = 'monuments' | 'players' | 'sleepers' | 'cupboards' | 'plugins' | 'grid'

const layerLabels: Record<Layer, string> = {
  monuments: 'Monuments',
  players: 'Players',
  sleepers: 'Sleepers',
  cupboards: 'Cupboards',
  plugins: 'Plugin markers',
  grid: 'Grid',
}

function isVisible(marker: MapMarker, layers: Record<Layer, boolean>) {
  if (marker.kind === 'monument') return layers.monuments
  if (marker.kind === 'player') return marker.online ? layers.players : layers.sleepers
  if (marker.kind === 'cupboard') return layers.cupboards
  return layers.plugins
}

export function LiveMapPage() {
  const [selectedId, setSelectedId] = useState<string | null>(null)
  const [cursor, setCursor] = useState<WorldPoint | null>(null)
  const [layers, setLayers] = useState<Record<Layer, boolean>>({
    monuments: true,
    players: true,
    sleepers: true,
    cupboards: true,
    plugins: false,
    grid: true,
  })

  const { data: map } = useMapInfo()
  const mapUrl = map?.imageUrl ?? ''
  const mapSize = map?.mapSize ?? mockMapSize
  const { isAuthenticated, role } = useAuth()
  const [adminModeEnabled] = useAdminMode()
  const adminMode = role === 'Admin' && adminModeEnabled
  const { data: account } = useAccount(isAuthenticated)
  const [inventoryOf, setInventoryOf] = useState<{ steamId: string; name: string } | null>(null)
  const { data: markerData } = useMapMarkers(adminMode)

  function inventoryAction(marker: MapMarker) {
    if (marker.kind !== 'player' || !marker.steamId) return undefined
    const { steamId, label } = marker
    if (!adminMode && steamId !== account?.steamId) return undefined
    return () => setInventoryOf({ steamId, name: label })
  }
  const markers = (markerData ?? []).map(toMapMarker).filter((m) => isVisible(m, layers))
  const cell = cursor ? gridCell(cursor, mapSize) : null

  return (
    <div className="absolute inset-0">
      <MapViewport imageUrl={mapUrl || FALLBACK_MAP} fallbackUrl={FALLBACK_MAP} mapSize={mapSize} onCursorMove={setCursor}
        onBackgroundClick={() => setSelectedId(null)}
      >
        {layers.grid && <GridLayer mapSize={mapSize} />}
        <MarkerLayer markers={markers} mapSize={mapSize} selectedId={selectedId} onSelect={setSelectedId} inventoryAction={inventoryAction} />
      </MapViewport>

      <h1 className="heading pointer-events-none absolute top-5 left-8 z-10 text-5xl text-white drop-shadow-[0_2px_6px_rgba(0,0,0,0.8)] sm:text-6xl">
        Live Map
      </h1>

      <div className="pointer-events-none absolute top-16 right-8 bottom-6 z-10 flex w-72 flex-col items-end gap-4">
      <CollapsiblePanel
        title="Map Settings"
        side="right"
        className="relative! w-72 shrink-0 items-end"
        bodyClassName="w-72 p-4"
      >
        <ul className="space-y-2">
          {/*Temporarily disabled plugins tab as no usage for now*/}
          {(Object.keys(layerLabels) as Layer[]).filter(value => value != 'plugins').map((layer) => (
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
          <dt className="text-rust-muted">Players online</dt>
          <dd className="text-right tabular-nums">{map?.status?.onlineCount ?? '—'}</dd>
          <dt className="text-rust-muted">Sleepers</dt>
          <dd className="text-right tabular-nums">{map?.status?.sleeperCount ?? '—'}</dd>
          <dt className="text-rust-muted">Server FPS</dt>
          <dd className="text-right tabular-nums">{map?.status?.fps || '—'}</dd>
          <dt className="text-rust-muted">Cursor</dt>
          <dd className="text-right tabular-nums">
            {cell && cursor ? `${cell} (${Math.round(cursor.x)}, ${Math.round(cursor.z)})` : '—'}
          </dd>
        </dl>
      </CollapsiblePanel>

      <CollapsiblePanel title="Players" side="right" className="relative! min-h-0 w-72 items-end" bodyClassName="flex w-72 flex-col p-4 text-sm">
        <PlayerList adminMode={adminMode} />
      </CollapsiblePanel>
      </div>

      <CollapsiblePanel title="Game Chat" side="left" className="bottom-6 left-8 max-h-[50vh] w-96 max-w-[calc(100%-4rem)]" bodyClassName="flex flex-col">
        <GameChat />
      </CollapsiblePanel>

      {inventoryOf && (
        <InventoryModal steamId={inventoryOf.steamId} name={inventoryOf.name} onClose={() => setInventoryOf(null)} />
      )}
    </div>
  )
}
