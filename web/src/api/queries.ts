import axios from 'axios'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { api } from './client'
import type {
  Inventory,
  PagedResult,
  PlayerDetails,
  PlayerListItem,
  StatsOverview,
  AccountInfo,
  MapInfo,
  MarkerDto,
  ServerPlayers,
  ChatEntry,
} from './types'

export function useStats() {
  return useQuery({
    queryKey: ['stats'],
    queryFn: async () => (await api.get<StatsOverview>('/api/stats/overview')).data,
    refetchInterval: 30_000,
  })
}

export function usePlayers(search: string, page: number, pageSize = 20) {
  return useQuery({
    queryKey: ['players', search, page, pageSize],
    queryFn: async () =>
      (
        await api.get<PagedResult<PlayerListItem>>('/api/players', {
          params: { search: search || undefined, page, pageSize },
        })
      ).data,
    placeholderData: keepPreviousData,
  })
}

export function usePlayer(id: string) {
  return useQuery({
    queryKey: ['player', id],
    queryFn: async () => (await api.get<PlayerDetails>(`/api/players/${id}`)).data,
  })
}

export function usePlayerInventory(id: string) {
  return useQuery({
    queryKey: ['inventory', id],
    queryFn: async () => {
      try {
        return (await api.get<Inventory>(`/api/players/${id}/inventory`)).data
      } catch (error) {
        if (axios.isAxiosError(error) && error.response?.status === 404) return null
        throw error
      }
    },
  })
}

export function useMapInfo() {
  return useQuery({
    queryKey: ['map'],
    queryFn: async () => {
      try {
        return (await api.get<MapInfo>('/api/map')).data
      } catch (error) {
        if (axios.isAxiosError(error) && error.response?.status === 404) return null
        throw error
      }
    },
    refetchInterval: (query) => (query.state.data?.imageUrl ? 30_000 : 10_000),
  })
}

export function useMapMarkers(adminMode: boolean) {
  return useQuery({
    queryKey: ['map', 'markers', adminMode],
    queryFn: async () => (await api.get<MarkerDto[]>('/api/map/markers', { params: { adminMode } })).data,
    refetchInterval: 2_500,
  })
}

export function useMapInventory(steamId: string) {
  return useQuery({
    queryKey: ['map', 'inventory', steamId],
    queryFn: async () => {
      try {
        return (await api.get<Inventory>(`/api/map/players/${steamId}/inventory`)).data
      } catch (error) {
        if (axios.isAxiosError(error) && error.response?.status === 404) return null
        throw error
      }
    },
    refetchInterval: 10_000,
  })
}

export function useServerPlayers(adminMode: boolean) {
  return useQuery({
    queryKey: ['map', 'players', adminMode],
    queryFn: async () => (await api.get<ServerPlayers>('/api/map/players', { params: { adminMode } })).data,
    refetchInterval: 5_000,
  })
}

export function useChat() {
  return useQuery({
    queryKey: ['chat'],
    queryFn: async () => (await api.get<ChatEntry[]>('/api/chat')).data,
    refetchInterval: 2_000,
  })
}

export function useSendChat() {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: async (text: string) => {
      await api.post('/api/chat', { text })
    },
    onSuccess: () => queryClient.invalidateQueries({ queryKey: ['chat'] }),
  })
}

export function useAccount(enabled: boolean) {
  return useQuery({
    queryKey: ['account'],
    queryFn: async () => (await api.get<AccountInfo>('/api/account')).data,
    enabled,
    staleTime: 60_000,
  })
}

export function useDeleteAccount() {
  return useMutation({
    mutationFn: async () => {
      await api.delete('/api/account')
    },
  })
}
