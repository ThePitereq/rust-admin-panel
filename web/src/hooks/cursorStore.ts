import { useSyncExternalStore } from 'react'
import type { WorldPoint } from '../components/map/mapTypes'

let cursor: WorldPoint | null = null
const listeners = new Set<() => void>()

export function setCursor(point: WorldPoint | null) {
  cursor = point
  listeners.forEach((listener) => listener())
}

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

export const useCursor = () => useSyncExternalStore(subscribe, () => cursor)
