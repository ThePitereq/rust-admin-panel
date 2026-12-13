import { useEffect } from 'react'
import type { ReactNode } from 'react'

interface ModalProps {
  title: string
  info?: ReactNode
  onClose: () => void
  fullScreen?: boolean
  maxHeight?: string
  children: ReactNode
}

export function Modal({ title, info, onClose, fullScreen = false, maxHeight = 'max-h-full', children }: ModalProps) {
  useEffect(() => {
    const onKeyDown = (event: KeyboardEvent) => {
      if (event.key === 'Escape') onClose()
    }
    document.addEventListener('keydown', onKeyDown)
    return () => document.removeEventListener('keydown', onKeyDown)
  }, [onClose])

  return (
    <div
      className={`${fullScreen ? 'fixed' : 'absolute'} inset-0 z-50 grid grid-cols-[minmax(0,auto)] place-content-center place-items-center bg-black/60 p-2 md:p-4`}
      onClick={onClose}
    >
      <div
        role="dialog"
        aria-label={title}
        onClick={(e) => e.stopPropagation()}
        className={`flex ${maxHeight} max-w-full flex-col border-2 border-rust-red bg-rust-black/85 shadow-xl backdrop-blur-sm`}
      >
        <div className="flex h-14 shrink-0 items-center gap-3 bg-white/10 pr-2.5 pl-3 md:gap-4 md:pl-5">
          <h2 className="heading min-w-0 truncate pt-1 text-2xl leading-none text-white md:text-4xl">{title}</h2>
          {info && <span className="ml-auto shrink-0 pt-0.5 text-xs text-rust-muted md:text-sm">{info}</span>}
          <button
            type="button"
            onClick={onClose}
            title="Close"
            className={`grid size-9 shrink-0 cursor-pointer place-items-center bg-rust-red text-2xl leading-none font-bold text-white hover:brightness-110 ${info ? '' : 'ml-auto'}`}
          >
            ×
          </button>
        </div>
        <div className="chat-scroll min-h-0 overflow-auto p-3 md:p-5">{children}</div>
      </div>
    </div>
  )
}
