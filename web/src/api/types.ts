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
  skinTitle?: string | null
  skinIconUrl?: string | null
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
  displayName: string | null
  avatarUrl: string | null
}

export interface ServerPlayer {
  steamId: string
  name: string
  avatarUrl: string | null
  lastOnline: string | null
}

export interface ServerPlayers {
  online: ServerPlayer[]
  sleepers: ServerPlayer[] | null
}

export interface ServerStatus {
  onlineCount: number
  sleeperCount: number
  fps: number
}

export interface MapInfo {
  status: ServerStatus | null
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
  | 'Cupboard'

export interface MarkerDto {
  type: MarkerType
  key: string
  x: number
  z: number
  label: string
  details: Record<string, string>
  avatarUrl: string | null
}

export interface ChatEntry {
  id: string
  type: 'Message' | 'Connected' | 'Disconnected'
  author: string
  text: string
  sentAt: string
  fromWeb: boolean
}
