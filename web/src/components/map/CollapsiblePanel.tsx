import { useState } from 'react'
import type { ReactNode } from 'react'

interface Props {
  title: string
  side: 'left' | 'right'
  className?: string
  bodyClassName?: string
  children: ReactNode
}

function Chevron({ pointsTo }: { pointsTo: 'left' | 'right' }) {
  return (
    <svg width="14" height="14" viewBox="0 0 14 14" className={pointsTo === 'left' ? 'rotate-180' : ''}>
      <path d="M4 1.5 9.5 7 4 12.5" fill="none" stroke="currentColor" strokeWidth="2" />
    </svg>
  )
}

export function CollapsiblePanel({ title, side, className = '', bodyClassName = '', children }: Props) {
  const [open, setOpen] = useState(true)
  const toggle = (
    <button
      type="button"
      onClick={() => setOpen((o) => !o)}
      title={open ? `Hide ${title.toLowerCase()}` : `Show ${title.toLowerCase()}`}
      aria-expanded={open}
      className="grid size-8 place-items-center bg-rust-black/70 text-rust-text hover:bg-rust-red hover:text-white"
    >
      <Chevron pointsTo={open === (side === 'left') ? 'left' : 'right'} />
    </button>
  )

  return (
    <section data-map-ui className={`pointer-events-auto absolute z-10 flex flex-col ${className}`}>
      <div className={`flex items-center gap-3 ${side === 'right' ? 'flex-row-reverse' : ''}`}>
        <h2 className="heading text-3xl text-white drop-shadow-[0_2px_4px_rgba(0,0,0,0.8)]">{title}</h2>
        {toggle}
      </div>
      {open && (
        <div className={`mt-2 min-h-0 flex-1 bg-rust-black/55 backdrop-blur-sm ${bodyClassName}`}>{children}</div>
      )}
    </section>
  )
}
