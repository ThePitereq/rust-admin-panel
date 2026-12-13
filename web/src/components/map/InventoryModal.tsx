import { useState } from 'react'
import { createPortal } from 'react-dom'
import type { Inventory } from '../../api/types'
import { formatHowLongAgo } from '../../lib/format'
import { Modal } from '../Modal'
import { useMapInventory } from '../../api/queries'

type Item = Inventory['items'][number]

const BELT = { start: 0, size: 6 }
const MAIN = { start: 6, size: 24 }
const WEAR = { start: 30, size: 10 }
const BACKPACK = { start: 40, size: 28 }
const WEAR_SLOTS = 7

const isBackpack = (item: Item) => item.itemShortname.includes('backpack')

const iconUrl = (shortname: string) => `/api/assets/icon?shortname=${encodeURIComponent(shortname)}`

function formatAmount(amount: number) {
  if (amount >= 999_995) return `${+(amount / 1_000_000).toFixed(2)}m`
  if (amount >= 1000) return `${+(amount / 1000).toFixed(2)}k`
  return String(amount)
}

function slotsOf(items: Item[], range: { start: number; size: number }) {
  return Array.from({ length: range.size }, (_, i) => items.find((item) => item.slot === range.start + i))
}

function Slot({ item, selected = false }: { item?: Item; selected?: boolean }) {
  const [broken, setBroken] = useState<string | null>(null)
  const [tip, setTip] = useState<{ x: number; y: number; maxWidth: number; shown: boolean } | null>(null)
  const baseSrc = item ? iconUrl(item.itemShortname) : ''
  const src = item?.skinIconUrl && broken !== item.skinIconUrl ? item.skinIconUrl : baseSrc
  const show = (el: HTMLElement) => {
    const r = el.getBoundingClientRect()
    const panel = el.closest('[role="dialog"]')?.getBoundingClientRect().width ?? window.innerWidth
    setTip({ x: r.left + r.width / 2, y: r.top, maxWidth: Math.max(panel * 0.35, 200), shown: true })
  }
  return (
    <div
      onMouseEnter={(e) => item && show(e.currentTarget)}
      onMouseLeave={() => setTip((v) => v && { ...v, shown: false })}
      className={`relative size-(--slot) ${selected ? 'bg-sky-700/80' : 'bg-white/12'}`}>
      {item &&
        (broken === baseSrc ? (
          <span className="absolute inset-0 grid place-items-center p-0.5 text-center text-[10px] leading-tight break-all">
            {item.itemShortname}
          </span>
        ) : (
          <img
            src={src}
            alt={item.itemDisplayName || item.itemShortname}
            onError={() => setBroken(src)}
            className="absolute inset-0 size-full object-contain p-1"
          />
        ))}
      {item &&
        tip?.shown &&
        createPortal(
          <div
            style={{ left: tip.x, top: tip.y, maxWidth: tip.maxWidth }}
            className="pointer-events-none fixed z-[60] mb-2 -translate-x-1/2 -translate-y-full w-max border-2 border-rust-red bg-rust-black/90 px-2 py-1 text-center break-words"
          >
            <div className="text-sm leading-tight font-normal text-rust-text">
              x{item.amount.toLocaleString('en-US')} {item.itemDisplayName || item.itemShortname}
            </div>
            {item.itemText && <div className="text-xs font-normal whitespace-pre-line text-rust-muted">{item.itemText}</div>}
          </div>,
          document.body,
        )}
      {item && item.amount > 1 && (
        <span className="absolute right-0.5 bottom-0 text-[10px] font-bold text-rust-muted sm:right-1 sm:bottom-0.5 sm:text-base [text-shadow:0_1px_2px_black]">
          x{formatAmount(item.amount)}
        </span>
      )}
    </div>
  )
}

const grid = (columns: number) => ({ gridTemplateColumns: `repeat(${columns}, var(--slot))` })

function Label({ children }: { children: string }) {
  return <h3 className="heading mb-1.5 text-2xl leading-none text-rust-text lg:text-3xl">{children}</h3>
}

function Contents({ items }: { items: Item[] }) {
  const wear = items.filter((i) => i.slot >= WEAR.start && i.slot < WEAR.start + WEAR.size)
  const backpack = wear.find(isBackpack)
  const clothing = wear.filter((i) => !isBackpack(i))
  const backpackItems = slotsOf(items, BACKPACK)
  const backpackUsed = backpackItems.filter(Boolean).length

  return (
    <div>
      <div className="flex flex-col-reverse gap-6 lg:flex-row lg:items-stretch lg:gap-10">
        <div className="flex flex-col justify-between gap-6 [--slot:min(2.8rem,calc((100vw_-_6rem)/7))] lg:[--slot:2.8rem]">
          <div>
            <Label>Backpack content</Label>
            <div className="grid gap-1.5" style={grid(4)}>
              {backpackItems.map((item, i) => (
                <Slot key={i} item={item} />
              ))}
            </div>
          </div>
          <div>
            <Label>Clothing</Label>
            <div className="relative mb-1.5 w-(--slot)">
              <Slot item={backpack} />
              {backpack && (
                <span className="absolute right-1 bottom-0.5 text-sm font-bold text-rust-muted [text-shadow:0_1px_2px_black]">
                  {backpackUsed}/{BACKPACK.size}
                </span>
              )}
            </div>
            <div className="grid gap-1.5" style={grid(WEAR_SLOTS)}>
              {Array.from({ length: WEAR_SLOTS }, (_, i) => (
                <Slot key={i} item={clothing[i]} />
              ))}
            </div>
          </div>
        </div>

        <div className="flex flex-col justify-between gap-6 [--slot:min(5.2rem,calc((100vw_-_5.5rem)/6))] lg:[--slot:5.2rem]">
          <div>
            <Label>Inventory</Label>
            <div className="grid gap-1.5" style={grid(6)}>
              {slotsOf(items, MAIN).map((item, i) => (
                <Slot key={i} item={item} />
              ))}
            </div>
          </div>
          <div>
            <Label>Belt</Label>
            <div className="grid gap-1.5" style={grid(6)}>
              {slotsOf(items, BELT).map((item, i) => (
                <Slot key={i} item={item} />
              ))}
            </div>
          </div>
        </div>
      </div>
    </div>
  )
}

export function InventoryModal({ steamId, name, onClose }: { steamId: string; name: string; onClose: () => void }) {
  const { data, isLoading, isError } = useMapInventory(steamId)

  return (
    <Modal
      title={`${name}'s inventory`}
      info={data && `Saved ${formatHowLongAgo(data.capturedAt)}`}
      onClose={onClose}
    >
      {isLoading && <p className="text-rust-muted">Loading...</p>}
      {isError && <p className="text-red-400">Can't load the inventory.</p>}
      {data === null && <p className="text-rust-muted">No inventory saved in this wipe yet.</p>}
      {data && <Contents items={data.items} />}
    </Modal>
  )
}
