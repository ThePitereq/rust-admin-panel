import { useEffect, useRef, useState } from 'react'
import type { ReactNode } from 'react'
import { useAuth } from '../auth/useAuth'
import { useAdminMode } from '../hooks/useAdminMode'
import { useSiteBranding } from '../hooks/useSiteBranding'
import { TextModal } from './TextModal'
import { AccountDropdown } from './AccountDropdown'
import { DeleteAccountModal } from './DeleteAccountModal'

const STEAM_LOGIN_URL = `${import.meta.env.VITE_API_URL ?? ''}/api/auth/steam/login`

const navClass = (isActive: boolean) =>
  `heading flex h-12 items-center px-5 text-xl transition-colors md:h-full ${
    isActive
      ? 'bg-gradient-to-t from-rust-red/70 to-transparent text-white shadow-[inset_0_-2px_0_var(--color-rust-red)]'
      : 'text-rust-text/90 hover:text-white'
  }`

export function SiteLayout({ children }: { children: ReactNode }) {
  const { isAuthenticated, role } = useAuth()
  const [adminMode, setAdminMode] = useAdminMode()
  const { title, logo } = useSiteBranding()
  const [accountOpen, setAccountOpen] = useState(false)
  const [confirmDelete, setConfirmDelete] = useState(false)
  const [legalDoc, setLegalDoc] = useState<'terms' | 'privacy' | null>(null)
  const [menuOpen, setMenuOpen] = useState(false)
  const header = useRef<HTMLElement>(null)

  useEffect(() => {
    if (!menuOpen) return
    const onPointerDown = (event: PointerEvent) => {
      if (header.current?.contains(event.target as Node)) return
      setMenuOpen(false)
      setAccountOpen(false)
    }
    document.addEventListener('pointerdown', onPointerDown, true)
    return () => document.removeEventListener('pointerdown', onPointerDown, true)
  }, [menuOpen])

  return (
    <div className="flex h-dvh flex-col">
      <header ref={header} className="relative z-40 h-14 shrink-0 bg-rust-black">
        <div className="mx-auto flex h-full max-w-7xl items-center px-4">
          <a href="/" className="flex min-w-0 items-center gap-3">
            <img src={logo} alt="" className="size-8 shrink-0 object-contain" />
            <span className="heading truncate pt-1 text-2xl leading-none text-white sm:text-3xl">{title}</span>
          </a>
          <button
            type="button"
            title="Menu"
            aria-expanded={menuOpen}
            onClick={() => {
              setMenuOpen(!menuOpen)
              setAccountOpen(false)
            }}
            className="ml-auto grid size-10 shrink-0 cursor-pointer place-items-center text-rust-text hover:text-white md:hidden"
          >
            <svg width="24" height="24" viewBox="0 0 24 24" stroke="currentColor" strokeWidth="2.5">
              <path d="M3 6h18M3 12h18M3 18h18" />
            </svg>
          </button>
          <nav
            className={`${menuOpen ? 'flex' : 'hidden'} absolute top-full right-0 w-72 flex-col border-2 border-rust-red bg-rust-black/95 md:static md:ml-auto md:flex md:h-full md:w-auto md:flex-row md:border-0 md:bg-transparent`}
          >
            <a href="/" className={navClass(true)}>Live Map</a>
            {isAuthenticated ? (
              <div className="relative flex flex-col md:h-full md:flex-row">
                <button
                  type="button"
                  aria-expanded={accountOpen}
                  onClick={() => setAccountOpen(!accountOpen)}
                  className={`cursor-pointer ${navClass(accountOpen)}`}
                >
                  Account
                </button>
                {accountOpen && (
                  <AccountDropdown
                    onClose={() => setAccountOpen(false)}
                    onDelete={() => {
                      setAccountOpen(false)
                      setMenuOpen(false)
                      setConfirmDelete(true)
                    }}
                  />
                )}
              </div>
            ) : (
              <a href={STEAM_LOGIN_URL} className={navClass(false)}>Login</a>
            )}
            {role === 'Admin' && (
              <button
                type="button"
                aria-pressed={adminMode}
                onClick={() => setAdminMode(!adminMode)}
                className={`heading flex h-12 cursor-pointer items-center px-5 text-xl whitespace-nowrap transition-colors md:h-full ${
                  adminMode ? 'text-rust-red' : 'text-rust-muted hover:text-white'
                }`}
              >
                Admin mode {adminMode ? 'on' : 'off'}
              </button>
            )}
          </nav>
        </div>
      </header>

      <main className="relative min-h-0 flex-1">
        {children}
      </main>

      <footer className="h-9 shrink-0 bg-rust-black text-xs sm:h-11 sm:text-sm">
        <div className="mx-auto flex h-full max-w-7xl items-center justify-center px-3 sm:justify-start sm:px-4">
          <span className="heading hidden text-lg text-white sm:inline">Rust Web Panel</span>
          <span className="whitespace-nowrap text-rust-muted sm:ml-auto">
            <button type="button" onClick={() => setLegalDoc('terms')} className="cursor-pointer hover:text-white">Terms</button>
            <span className="mx-1.5">|</span>
            <button type="button" onClick={() => setLegalDoc('privacy')} className="cursor-pointer hover:text-white">Privacy Policy</button>
            <span className="mx-1.5">|</span>
            Powered by{' '}
            <a href="https://github.com/ThePitereq/rust-admin-panel" target="_blank" rel="noopener noreferrer" className="hover:text-white">ThePitereq</a>
          </span>
        </div>
      </footer>
      {confirmDelete && <DeleteAccountModal onClose={() => setConfirmDelete(false)} />}
      {legalDoc === 'terms' && <TextModal title="Terms" file="/terms.txt" onClose={() => setLegalDoc(null)} />}
      {legalDoc === 'privacy' && <TextModal title="Privacy Policy" file="/privacy.txt" onClose={() => setLegalDoc(null)} />}
    </div>
  )
}
