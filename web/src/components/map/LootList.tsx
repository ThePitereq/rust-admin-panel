import { useState } from 'react'
import { LOOT, lootIcon } from './lootIcons'

function LootIcon({ name, icon }: { name: string; icon: string }) {
  const [broken, setBroken] = useState(false)
  if (broken) return <span className="text-[10px] leading-tight break-all">{name}</span>
  return <img src={icon} alt={name} onError={() => setBroken(true)} className="size-full object-contain" />
}

export function LootList({ details }: { details?: { label: string; value: string }[] }) {
  const counts = new Map(details?.map((d) => [d.label, d.value]))
  const loot = [...LOOT].filter(([name]) => counts.has(name))

  return (
    <div className="mt-2 border-t border-rust-red/70 pt-2">
      <h4 className="heading text-lg leading-none text-rust-text">Loot</h4>
      {loot.length === 0 ? (
        <p className="mt-1 text-sm text-rust-muted">Nothing right now.</p>
      ) : (
        <ul className="mt-1.5 grid grid-cols-5 gap-1.5">
          {loot.map(([name, label]) => (
            <li key={name} title={label} className="relative grid aspect-square place-items-center bg-white/12 p-1">
              <LootIcon name={label} icon={lootIcon(name)} />
              <span className="absolute right-1 bottom-0.5 text-xs font-bold text-white [text-shadow:0_1px_2px_black]">
                x{counts.get(name)}
              </span>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
