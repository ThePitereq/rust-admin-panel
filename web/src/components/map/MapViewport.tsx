import { useCallback, useEffect, useLayoutEffect, useRef, useState } from 'react'
import type { CSSProperties, PointerEvent as ReactPointerEvent, ReactNode } from 'react'
import { imageExtent } from './mapTypes'
import type { WorldPoint } from './mapTypes'

interface View {
  x: number
  y: number
  scale: number
}

interface Props {
  imageUrl: string
  fallbackUrl: string
  mapSize: number
  onCursorMove?: (point: WorldPoint | null) => void
  onBackgroundClick?: () => void
  children?: ReactNode
}

const MIN_SCALE = 1
const WHEEL_SENSITIVITY = 0.0015

export function MapViewport({ imageUrl, fallbackUrl, mapSize, onCursorMove, onBackgroundClick, children }: Props) {
  const containerRef = useRef<HTMLDivElement>(null)
  const [size, setSize] = useState({ width: 0, height: 0 })
  const [view, setView] = useState<View>({ x: 0, y: 0, scale: 1 })
  const [src, setSrc] = useState(imageUrl)
  const [naturalWidth, setNaturalWidth] = useState(0)
  const pointers = useRef(new Map<number, { x: number; y: number }>())
  const downAt = useRef<{ x: number; y: number } | null>(null)
  const gesture = useRef<{ distance: number; midX: number; midY: number } | null>(null)
  const base = Math.max(size.width, size.height)
  const maxScale = Math.max(4, base > 0 && naturalWidth > 0 ? (naturalWidth / base) * 2 : 4)

  useEffect(() => setSrc(imageUrl), [imageUrl])

  useLayoutEffect(() => {
    const el = containerRef.current
    if (!el) return
    const observer = new ResizeObserver(([entry]) => {
      const { width, height } = entry.contentRect
      setSize({ width, height })
    })
    observer.observe(el)
    return () => observer.disconnect()
  }, [])

  const clamp = useCallback(
    (v: View): View => {
      const scale = Math.min(maxScale, Math.max(MIN_SCALE, v.scale))
      const extent = base * scale
      const clampAxis = (value: number, viewport: number) => Math.min(0, Math.max(viewport - extent, value))
      return { scale, x: clampAxis(v.x, size.width), y: clampAxis(v.y, size.height) }
    },
    [base, maxScale, size.width, size.height],
  )

  const reset = useCallback(() => {
    setView({ scale: 1, x: (size.width - base) / 2, y: (size.height - base) / 2 })
  }, [base, size.width, size.height])

  useEffect(() => {
    if (base > 0) reset()
  }, [base, reset])

  const zoomAt = useCallback(
    (factor: number, px: number, py: number) => {
      setView((v) => {
        const scale = Math.min(maxScale, Math.max(MIN_SCALE, v.scale * factor))
        const ratio = scale / v.scale
        return clamp({ scale, x: px - (px - v.x) * ratio, y: py - (py - v.y) * ratio })
      })
    },
    [clamp, maxScale],
  )

  useEffect(() => {
    const el = containerRef.current
    if (!el) return
    const onWheel = (e: WheelEvent) => {
      e.preventDefault()
      const rect = el.getBoundingClientRect()
      zoomAt(Math.exp(-e.deltaY * WHEEL_SENSITIVITY), e.clientX - rect.left, e.clientY - rect.top)
    }
    el.addEventListener('wheel', onWheel, { passive: false })
    return () => el.removeEventListener('wheel', onWheel)
  }, [zoomAt])

  const localPoint = (e: { clientX: number; clientY: number }) => {
    const rect = containerRef.current!.getBoundingClientRect()
    return { x: e.clientX - rect.left, y: e.clientY - rect.top }
  }

  const pinchState = () => {
    const [a, b] = [...pointers.current.values()]
    return { distance: Math.hypot(a.x - b.x, a.y - b.y), midX: (a.x + b.x) / 2, midY: (a.y + b.y) / 2 }
  }

  const onPointerDown = (e: ReactPointerEvent) => {
    if ((e.target as HTMLElement).closest('[data-map-ui]')) return
    e.currentTarget.setPointerCapture(e.pointerId)
    pointers.current.set(e.pointerId, localPoint(e))
    downAt.current = pointers.current.size === 1 ? localPoint(e) : null
    gesture.current = pointers.current.size === 2 ? pinchState() : null
  }

  const onPointerMove = (e: ReactPointerEvent) => {
    const p = localPoint(e)
    if (onCursorMove && base > 0) {
      const fx = (p.x - view.x) / (base * view.scale)
      const fy = (p.y - view.y) / (base * view.scale)
      const extent = imageExtent(mapSize)
      onCursorMove({ x: fx * extent - extent / 2, z: extent / 2 - fy * extent })
    }

    const previous = pointers.current.get(e.pointerId)
    if (!previous) return
    pointers.current.set(e.pointerId, p)

    if (pointers.current.size === 1) {
      setView((v) => clamp({ ...v, x: v.x + p.x - previous.x, y: v.y + p.y - previous.y }))
    } else if (pointers.current.size === 2 && gesture.current) {
      const next = pinchState()
      const last = gesture.current
      setView((v) => {
        const scale = Math.min(maxScale, Math.max(MIN_SCALE, (v.scale * next.distance) / last.distance))
        const ratio = scale / v.scale
        return clamp({
          scale,
          x: next.midX - (last.midX - v.x) * ratio,
          y: next.midY - (last.midY - v.y) * ratio,
        })
      })
      gesture.current = next
    }
  }

  const onPointerUp = (e: ReactPointerEvent) => {
    const start = downAt.current
    if (start && pointers.current.size === 1 && pointers.current.has(e.pointerId)) {
      const p = localPoint(e)
      if (Math.hypot(p.x - start.x, p.y - start.y) < 4) onBackgroundClick?.()
    }
    downAt.current = null
    pointers.current.delete(e.pointerId)
    gesture.current = pointers.current.size === 2 ? pinchState() : null
  }

  const extent = base * view.scale
  const worldStyle: CSSProperties = {
    left: view.x,
    top: view.y,
    width: extent,
    height: extent,
  }

  return (
    <div
      ref={containerRef}
      className="relative h-full w-full touch-none overflow-hidden bg-[#0b3a4a] select-none active:cursor-grabbing"
      onPointerDown={onPointerDown}
      onPointerMove={onPointerMove}
      onPointerUp={onPointerUp}
      onPointerCancel={onPointerUp}
      onPointerLeave={() => onCursorMove?.(null)}
      onDoubleClick={(e) => {
        if ((e.target as HTMLElement).closest('[data-map-ui]')) return
        const p = localPoint(e)
        zoomAt(2, p.x, p.y)
      }}
    >
      {base > 0 && (
        <div className="absolute" style={worldStyle}>
          <img
            src={src}
            alt="Map"
            draggable={false}
            decoding="async"
            className="pointer-events-none absolute inset-0 size-full"
            onLoad={(e) => setNaturalWidth(e.currentTarget.naturalWidth)}
            onError={() => src !== fallbackUrl && setSrc(fallbackUrl)}
          />
          {children}
        </div>
      )}

      <div data-map-ui className="absolute right-4 bottom-4 z-20 flex flex-col max-md:hidden bg-rust-black/80 shadow-lg">
        {[
          { label: '+', title: 'Zoom in', action: () => zoomAt(1.5, size.width / 2, size.height / 2) },
          { label: '−', title: 'Zoom out', action: () => zoomAt(1 / 1.5, size.width / 2, size.height / 2) },
          { label: '⤢', title: 'Reset view', action: reset },
        ].map((b) => (
          <button
            key={b.title}
            type="button"
            title={b.title}
            onClick={b.action}
            className="heading size-9 text-2xl text-rust-text hover:bg-rust-red hover:text-white"
          >
            {b.label}
          </button>
        ))}
      </div>
    </div>
  )
}
