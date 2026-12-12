import type { CSSProperties } from 'react'
import { LootList } from './LootList'
import { columnLabel, gridInfo, imageExtent, toFraction } from './mapTypes'
import type { MapMarker } from './mapTypes'

const at = (fx: number, fy: number): CSSProperties => ({ left: `${fx * 100}%`, top: `${fy * 100}%` })

function Tooltip({ text }: { text: string }) {
  return (
    <span className="pointer-events-none absolute bottom-full left-1/2 mb-1 -translate-x-1/2 bg-rust-black/90 px-2 py-0.5 text-xs whitespace-nowrap text-rust-text opacity-0 transition-opacity group-hover:opacity-100">
      {text}
    </span>
  )
}

export const DEFAULT_AVATAR = '/default_avatar.png'

const ROUND_HEAD = 'M14 35C14 35 2 22 2 14a12 12 0 0 1 24 0c0 8-12 21-12 21Z'
const SQUARE_HEAD = 'M4 2h20a2 2 0 0 1 2 2v20a2 2 0 0 1-2 2h-6l-4 9-4-9H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2Z'

function MarkerPin({ marker }: { marker: MapMarker }) {
  const fallback = marker.kind === 'player' && !marker.online ? 'var(--color-rust-muted)' : 'var(--color-rust-red)'
  const color = marker.color ?? fallback
  const scale = 1.5 * (marker.size ?? (marker.kind === 'point' ? 1.25 : 1))
  const square = marker.shape === 'square'
  const path = square ? SQUARE_HEAD : ROUND_HEAD
  const clipId = `pin-avatar-${marker.id.replace(/[^\w-]/g, '-')}`
  const ink = marker.outline ? color : 'var(--color-rust-900)'
  const iconIsImage = /^(https?:\/\/|\/)/.test(marker.icon ?? '')
  const iconSrc = marker.icon?.startsWith('http') ? `/api/assets/icon?url=${encodeURIComponent(marker.icon)}` : marker.icon

  let center
  if (iconIsImage) {
    center = (
      <>
        {marker.centerColor &&
          (square ? (
            <rect x="5" y="5" width="18" height="18" fill={marker.centerColor} />
          ) : (
            <circle cx="14" cy="14" r="9.5" fill={marker.centerColor} />
          ))}
        <image href={iconSrc} x="6" y="6" width="16" height="16" preserveAspectRatio="xMidYMid meet" />
      </>
    )
  } else if (marker.icon) {
    center = (
      <text x="14" y={square ? 19.5 : 19} textAnchor="middle" fontSize="15" fill={ink} fontFamily="Bebas Neue, sans-serif">
        {marker.icon}
      </text>
    )
  } else if (marker.avatarUrl !== undefined && !square) {
    center = (
      <>
        <clipPath id={clipId}>
          <circle cx="14" cy="14" r="9.5" />
        </clipPath>
        <image
          href={marker.avatarUrl ?? DEFAULT_AVATAR}
          onError={(e) => e.currentTarget.setAttribute('href', DEFAULT_AVATAR)}
          x="4.5"
          y="4.5"
          width="19"
          height="19"
          clipPath={`url(#${clipId})`}
          preserveAspectRatio="xMidYMid slice"
        />
      </>
    )
  } else if (marker.outline) {
    center = null
  } else {
    const fill = marker.centerColor ?? 'var(--color-rust-900)'
    center = square ? <rect x="8" y="8" width="12" height="12" fill={fill} /> : <circle cx="14" cy="14" r="7" fill={fill} />
  }

  return (
    <svg
      width={28 * scale}
      height={36 * scale}
      viewBox="-2 -2 32 40"
      overflow="visible"
      className="block drop-shadow-[0_2px_3px_rgba(0,0,0,0.6)]"
    >
      {marker.outline ? (
        <path d={path} fill="none" stroke={color} strokeWidth="3" strokeLinejoin="round" />
      ) : (
        <path d={path} fill={color} />
      )}
      {center}
    </svg>
  )
}

function InfoCard({ marker, onClose, onInventory }: { marker: MapMarker; onClose: () => void; onInventory?: () => void }) {
  const title = marker.kind === 'player' && !marker.online ? `${marker.label} (sleeping)` : marker.label
  return (
    <div className={`absolute bottom-full left-1/2 mb-3 -translate-x-1/2 cursor-default ${marker.kind === 'monument' ? 'w-72' : 'w-56'}`}>
      <div className="border-2 border-rust-red bg-rust-black/85 p-3 shadow-xl backdrop-blur-sm">
        <div className="flex items-start gap-2">
          <h3 className={`heading flex-1 leading-tight text-white ${marker.kind === 'monument' ? 'text-2xl' : 'text-xl'}`}>{title}</h3>
          <button type="button" onClick={onClose} title="Close" className="-mt-1 text-lg leading-none text-rust-muted hover:text-white">
            ×
          </button>
        </div>
        {marker.kind === 'monument' ? (
          <LootList details={marker.details} />
        ) : marker.details && marker.details.length > 0 ? (
          <dl className="mt-2 grid grid-cols-[auto_1fr] gap-x-3 gap-y-1 text-sm">
            {marker.details.map((d) => (
              <div key={d.label} className="contents">
                <dt className="text-rust-muted first-letter:uppercase">{d.label}</dt>
                <dd className="text-right">{d.value}</dd>
              </div>
            ))}
          </dl>
        ) : (
          <p className="mt-2 text-sm text-rust-muted">No details.</p>
        )}
        {onInventory && (
          <button
            type="button"
            onClick={onInventory}
            className="heading mt-3 w-full cursor-pointer bg-rust-red py-1 text-lg text-white hover:brightness-110"
          >
            Inventory
          </button>
        )}
      </div>
      <div className="mx-auto size-0 border-x-[9px] border-t-[9px] border-x-transparent border-t-rust-red" />
    </div>
  )
}

interface MarkerLayerProps {
  markers: MapMarker[]
  mapSize: number
  selectedId: string | null
  onSelect: (id: string | null) => void
  inventoryAction: (marker: MapMarker) => (() => void) | undefined
}

export function MarkerLayer({ markers, mapSize, selectedId, onSelect, inventoryAction }: MarkerLayerProps) {
  return (
    <>
      {markers.map((m) => {
        const { fx, fy } = toFraction(m.position, mapSize)
        const selected = m.id === selectedId

        if (m.kind === 'monument') {
          return (
            <div key={m.id} data-map-ui className={`absolute ${selected ? 'z-30' : 'z-0 hover:z-20'}`} style={at(fx, fy)}>
              <div className="relative -translate-x-1/2 -translate-y-1/2">
                {selected && <InfoCard marker={m} onClose={() => onSelect(null)} />}
                <button
                  type="button"
                  onClick={() => onSelect(selected ? null : m.id)}
                  className={`font-marker block cursor-pointer text-lg leading-none whitespace-nowrap transition-colors duration-300 [-webkit-text-stroke-width:2px] [paint-order:stroke_fill] [text-shadow:0_1px_6px_rgba(0,0,0,0.5)] ${
                    selected
                      ? 'text-rust-red [-webkit-text-stroke-color:var(--color-rust-black)]'
                      : 'text-rust-black [-webkit-text-stroke-color:var(--color-rust-text)] hover:text-rust-600'
                  }`}
                >
                  {m.label}
                </button>
              </div>
            </div>
          )
        }

        return (
          <div
            key={m.id}
            data-map-ui
            className={`absolute transition-[left,top] duration-1000 ease-out motion-reduce:transition-none ${selected ? 'z-30' : 'z-0 hover:z-20'}`}
            style={at(fx, fy)}
          >
            <div className="group relative -translate-x-1/2 -translate-y-full">
              {selected ? (
                <InfoCard marker={m} onClose={() => onSelect(null)} onInventory={inventoryAction(m)} />
              ) : (
                <Tooltip text={m.kind === 'player' && !m.online ? `${m.label} (sleeping)` : m.label} />
              )}
              <button
                type="button"
                onClick={() => onSelect(selected ? null : m.id)}
                className={`block origin-bottom cursor-pointer transition-transform hover:scale-110 ${selected ? 'scale-110' : ''}`}
              >
                <MarkerPin marker={m} />
              </button>
            </div>
          </div>
        )
      })}
    </>
  )
}

export function GridLayer({ mapSize }: { mapSize: number }) {
  const { cells, cellSize } = gridInfo(mapSize)
  const lines = Array.from({ length: cells + 1 }, (_, i) => i)
  const extent = imageExtent(mapSize)
  const left = `${(((extent - mapSize) / 2) / extent) * 100}%`
  const share = `${((cells * cellSize) / extent) * 100}%`
  return (
    <svg
      viewBox={`0 0 ${cells} ${cells}`}
      className="pointer-events-none absolute"
      style={{ left, top: left, width: share, height: share }}
    >
      <g stroke="rgba(0,0,0,0.3)" strokeWidth={1.25} vectorEffect="non-scaling-stroke">
        {lines.map((i) => (
          <g key={i}>
            <line x1={i} y1={0} x2={i} y2={cells} vectorEffect="non-scaling-stroke" />
            <line x1={0} y1={i} x2={cells} y2={i} vectorEffect="non-scaling-stroke" />
          </g>
        ))}
      </g>
      {lines.slice(0, -1).flatMap((c) =>
        lines.slice(0, -1).map((r) => (
          <text
            key={`${c}-${r}`}
            x={c + 0.06}
            y={r + 0.22}
            fontSize={0.17}
            fill="rgba(0,0,0,0.55)"
            fontFamily="Bebas Neue, sans-serif"
            fontWeight={400}
          >
            {columnLabel(c)}
            {r}
          </text>
        )),
      )}
    </svg>
  )
}
