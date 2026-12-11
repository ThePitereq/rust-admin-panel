import { useSyncExternalStore } from 'react'

const KEY = 'adminMode'
const listeners = new Set<() => void>()

function subscribe(listener: () => void) {
  listeners.add(listener)
  return () => {
    listeners.delete(listener)
  }
}

const read = () => localStorage.getItem(KEY) !== 'off'

function setAdminMode(on: boolean) {
  localStorage.setItem(KEY, on ? 'on' : 'off')
  listeners.forEach((listener) => listener())
}

export function useAdminMode() {
  return [useSyncExternalStore(subscribe, read), setAdminMode] as const
}
