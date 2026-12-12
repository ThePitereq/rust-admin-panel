import { useCursor } from '../../hooks/cursorStore'
import { gridCell } from './mapTypes'

export function CursorReadout({ mapSize }: { mapSize: number }) {
  const cursor = useCursor()
  const cell = cursor ? gridCell(cursor, mapSize) : null
  return <>{cell && cursor ? `${cell} (${Math.round(cursor.x)}, ${Math.round(cursor.z)})` : '—'}</>
}
