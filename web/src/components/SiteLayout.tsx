import { useState } from 'react'
import type { ReactNode } from 'react'
import { useAuth } from '../auth/useAuth'
import { useAdminMode } from '../hooks/useAdminMode'
import { useSiteBranding } from '../hooks/useSiteBranding'
import { TextModal } from './TextModal'
import { AccountDropdown } from './AccountDropdown'
import { DeleteAccountModal } from './DeleteAccountModal'

const STEAM_LOGIN_URL = `${import.meta.env.VITE_API_URL ?? ''}/api/auth/steam/login`

const navClass = (isActive: boolean) =>
  `heading flex h-full items-center px-5 text-xl transition-colors ${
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

  return (
    <div className="flex h-screen flex-col">
      <header className="h-14 shrink-0 bg-rust-black">
        <div className="mx-auto flex h-full max-w-7xl items-center px-4">
          <a href="/" className="flex items-center gap-3">
            <img src={logo} alt="" className="size-8 shrink-0 object-contain" />
            <span className="heading pt-1 text-2xl leading-none text-white sm:text-3xl">{title}</span>
          </a>
          <nav className="ml-auto flex h-full">
            <a href="/" className={navClass(true)}>Live Map</a>
            {isAuthenticated ? (
              <div className="relative flex h-full">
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
                className={`heading flex h-full cursor-pointer items-center px-5 text-xl transition-colors ${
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

      <footer className="h-11 shrink-0 bg-rust-black text-sm">
        <div className="mx-auto flex h-full max-w-7xl items-center px-4">
          <span className="heading text-lg text-white">Rust Web Panel</span>
          <span className="ml-auto text-rust-muted">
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
