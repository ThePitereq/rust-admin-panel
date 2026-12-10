export interface PagedResult<T> {
  items: T[]
  page: number
  pageSize: number
  totalCount: number
  totalPages: number
}

export interface PlayerListItem {
  id: string
  steamId: string
  displayName: string
  firstSeen: string
  lastSeen: string
}

export interface PlayerEvent {
  id: string
  type: string
  occurredAt: string
  data: unknown
}

export interface PlayerDetails extends PlayerListItem {
  recentEvents: PlayerEvent[]
}

export interface InventoryItem {
  itemShortname: string
  amount: number
  slot: number
  itemSkin: number
  itemDisplayName: string
  itemText: string
}

export interface Inventory {
  capturedAt: string
  items: InventoryItem[]
}

export interface StatsOverview {
  totalPlayers: number
  activePlayersLast24h: number
  totalEvents: number
  eventsToday: number
}

export interface SteamLoginResponse {
  token: string
  expiresAt: string
  steamId: string
  role: 'Player' | 'Broker' | 'Admin'
}

export interface AccountInfo {
  steamId: string
  role: string
  createdAt: string
  lastLoginAt: string
}

export interface MapInfo {
  wipeId: string
  mapSize: number
  imageUrl: string | null
}

export type MarkerType =
  | 'Player'
  | 'Sleeper'
  | 'Waypoint'
  | 'VirtualQuarry'
  | 'MonumentMutation'
  | 'RaidableBase'
  | 'Monument'

export interface MarkerDto {
  type: MarkerType
  key: string
  x: number
  z: number
  label: string
  details: Record<string, string>
  avatarUrl: string | null
}
