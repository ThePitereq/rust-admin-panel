export interface WorldPoint {
  x: number
  z: number
}

interface MarkerBase {
  id: string
  label: string
  position: WorldPoint
  details?: { label: string; value: string }[]
  color?: string
  size?: number
  shape?: 'round' | 'square'
  icon?: string
  centerColor?: string
  avatarUrl?: string | null
  outline?: boolean
}

export type MapMarker =
  | (MarkerBase & { kind: 'player'; online: boolean })
  | (MarkerBase & { kind: 'point' })
  | (MarkerBase & { kind: 'monument' })

export interface ChatMessage {
  id: string
  author: string
  text: string
  sentAt: string
}

export const OCEAN_MARGIN = 1000 //On facepunch-generated maps its 1000 by default, on user-generated maps its 500 by default.

export const imageExtent = (mapSize: number) => mapSize + 2 * OCEAN_MARGIN

export function gridInfo(mapSize: number) {
  const cells = Math.max(1, Math.floor(mapSize / 146.2857208251953 + 0.001))
  return { cells, cellSize: Math.floor(mapSize / cells) }
}

export function columnLabel(index: number): string {
  let label = ''
  let n = index
  do {
    label = String.fromCharCode(65 + (n % 26)) + label
    n = Math.floor(n / 26) - 1
  } while (n >= 0)
  return label
}

export function gridCell(point: WorldPoint, mapSize: number): string | null {
  const { cellSize } = gridInfo(mapSize)
  const dx = point.x + mapSize / 2
  const dy = mapSize / 2 - point.z
  if (dx < 0 || dy < 0 || dx > mapSize || dy > mapSize) return null
  return `${columnLabel(Math.floor(dx / cellSize))}${Math.floor(dy / cellSize)}`
}

export function toFraction(point: WorldPoint, mapSize: number) {
  const extent = imageExtent(mapSize)
  return { fx: (point.x + extent / 2) / extent, fy: (extent / 2 - point.z) / extent }
}
