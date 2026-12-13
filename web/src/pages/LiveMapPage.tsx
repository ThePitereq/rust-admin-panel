import { useState } from 'react'
import { useAccount, useMapInfo, useMapMarkers } from '../api/queries'
import { useAuth } from '../auth/useAuth'
import { CollapsiblePanel } from '../components/map/CollapsiblePanel'
import { CursorReadout } from '../components/map/CursorReadout'
import { GameChat } from '../components/map/GameChat'
import { InventoryModal } from '../components/map/InventoryModal'
import { GridLayer, MarkerLayer } from '../components/map/MapLayers'
import type { MapMarker } from '../components/map/mapTypes'
import { MapViewport } from '../components/map/MapViewport'
import { PlayerList } from '../components/map/PlayerList'
import { toMapMarker } from '../components/map/markerStyles'
import { mockMapSize } from '../components/map/mockMapData'
import { setCursor } from '../hooks/cursorStore'
import { useAdminMode } from '../hooks/useAdminMode'
import { useMediaQuery } from '../hooks/useMediaQuery'
import { useStoredToggles } from '../hooks/useStoredToggles'

const FALLBACK_MAP = '/procedural_template.jpg'

type Panel = 'settings' | 'players' | 'chat'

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
  const [layers, setLayer] = useStoredToggles<Layer>('mapLayers', {
    monuments: true,
    players: true,
    sleepers: true,
    cupboards: true,
    plugins: false,
    grid: true,
  })

  const isMobile = useMediaQuery('(max-width: 767px)')
  const [mobilePanel, setMobilePanel] = useState<Panel | null>(null)
  const [desktopPanels, setDesktopPanels] = useState<Record<Panel, boolean>>({ settings: true, players: true, chat: true })
  const isOpen = (panel: Panel) => (isMobile ? mobilePanel === panel : desktopPanels[panel])
  const toggle = (panel: Panel) =>
    isMobile
      ? setMobilePanel((current) => (current === panel ? null : panel))
      : setDesktopPanels((current) => ({ ...current, [panel]: !current[panel] }))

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

  return (
    <div className="absolute inset-0">
      <MapViewport imageUrl={mapUrl || FALLBACK_MAP} fallbackUrl={FALLBACK_MAP} mapSize={mapSize} onCursorMove={setCursor}
        onBackgroundClick={() => setSelectedId(null)}
      >
        {layers.grid && <GridLayer mapSize={mapSize} />}
        <MarkerLayer markers={markers} mapSize={mapSize} selectedId={selectedId} onSelect={setSelectedId} inventoryAction={inventoryAction} />
      </MapViewport>

      <h1 className="heading pointer-events-none absolute top-5 left-8 z-10 hidden text-6xl text-white drop-shadow-[0_2px_6px_rgba(0,0,0,0.8)] md:block">
        Live Map
      </h1>

      <div className="pointer-events-none absolute top-3 right-3 bottom-16 z-10 flex w-72 flex-col items-end gap-3 md:top-16 md:right-8 md:bottom-6 md:gap-4">
      <CollapsiblePanel
        title="Map Settings"
        side="right"
        open={isOpen('settings')}
        onToggle={() => toggle('settings')}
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
                  onChange={(e) => setLayer(layer, e.target.checked)}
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
          <dt className="text-rust-muted max-md:hidden">Cursor</dt>
          <dd className="text-right tabular-nums max-md:hidden">
            <CursorReadout mapSize={mapSize} />
          </dd>
        </dl>
      </CollapsiblePanel>

      <CollapsiblePanel title="Players" side="right" open={isOpen('players')} onToggle={() => toggle('players')} className="relative! min-h-0 w-72 items-end" bodyClassName="flex w-72 flex-col p-4 text-sm">
        <PlayerList adminMode={adminMode} />
      </CollapsiblePanel>
      </div>

      <CollapsiblePanel
        title="Game Chat"
        side="left"
        open={isOpen('chat')}
        onToggle={() => toggle('chat')}
        className={`bottom-3 left-3 z-30! max-h-[60%] md:right-auto md:bottom-6 md:left-8 md:max-h-[50vh] md:w-96 md:max-w-[calc(100%-4rem)] ${isOpen('chat') ? 'right-3' : ''}`}
        bodyClassName="flex flex-col"
      >
        <GameChat />
      </CollapsiblePanel>

      {inventoryOf && (
        <InventoryModal steamId={inventoryOf.steamId} name={inventoryOf.name} onClose={() => setInventoryOf(null)} />
      )}
    </div>
  )
}
