import { useState } from 'react'

export function useStoredToggles<K extends string>(storageKey: string, defaults: Record<K, boolean>) {
  const [toggles, setToggles] = useState<Record<K, boolean>>(() => {
    const result = { ...defaults }
    try {
      const stored = JSON.parse(localStorage.getItem(storageKey) ?? '{}') as Record<string, unknown> | null
      for (const key of Object.keys(defaults) as K[]) {
        const value = stored?.[key]
        if (typeof value === 'boolean') result[key] = value
      }
    } catch {
      //ay carrumba
    }
    return result
  })

  function setToggle(key: K, on: boolean) {
    const next = { ...toggles, [key]: on }
    setToggles(next)
    localStorage.setItem(storageKey, JSON.stringify(next))
  }

  return [toggles, setToggle] as const
}
