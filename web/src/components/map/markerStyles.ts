import type { MarkerDto, MarkerType } from '../../api/types'
import type { MapMarker } from './mapTypes'

type Look =
  | { kind: 'player'; online: boolean }
  | { kind: 'monument' }
  | { kind: 'point'; icon?: string; color?: string; centerColor?: string; shape?: 'round' | 'square'; outline?: boolean }

const looks: Record<MarkerType, Look> = {
  Player: { kind: 'player', online: true },
  Sleeper: { kind: 'player', online: false },
  Waypoint: { kind: 'point', color: '#d8a23a', centerColor: '#e2dad2' },
  VirtualQuarry: { kind: 'point', icon: 'Q', color: '#d8a23a', shape: 'square' },
  MonumentMutation: { kind: 'point', icon: 'M', color: '#6f8f3a', outline: true },
  RaidableBase: { kind: 'point', icon: 'R', color: '#3a7bd5', shape: 'square' },
  Monument: { kind: 'monument' },
}

export function toMapMarker(dto: MarkerDto): MapMarker {
  const look: Look = looks[dto.type] ?? { kind: 'point' }
  return {
    ...look,
    ...(look.kind === 'player' ? { avatarUrl: dto.avatarUrl } : {}),
    id: `${dto.type}:${dto.key}`,
    label: dto.label || dto.type,
    position: { x: dto.x, z: dto.z },
    details: Object.entries(dto.details).map(([label, value]) => ({ label, value })),
  }
}
