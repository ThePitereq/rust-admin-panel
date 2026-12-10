import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'

const navClass = ({ isActive }: { isActive: boolean }) =>
  `heading flex h-full items-center px-5 text-xl transition-colors ${
    isActive
      ? 'bg-gradient-to-t from-rust-red/70 to-transparent text-white shadow-[inset_0_-2px_0_var(--color-rust-red)]'
      : 'text-rust-text/90 hover:text-white'
  }`

export function SiteLayout() {
  const { isAuthenticated, role } = useAuth()

  return (
    <div className="flex h-screen flex-col">
      <header className="h-14 shrink-0 bg-rust-black">
        <div className="mx-auto flex h-full max-w-7xl items-center px-4">
          <NavLink to="/map" className="flex items-center gap-3">
            <span className="grid size-8 place-items-center bg-rust-red text-sm font-black text-rust-black">R</span>
            <span className="heading text-2xl text-white sm:text-3xl">Rust Web Panel</span>
          </NavLink>
          <nav className="ml-auto flex h-full">
            <NavLink to="/map" className={navClass}>Live Map</NavLink>
            <NavLink to="/stats" className={navClass}>Statistics</NavLink>
            <NavLink to="/vote" className={navClass}>Map Vote</NavLink>
            <NavLink to={isAuthenticated ? '/account' : '/login'} className={navClass}>
              {isAuthenticated ? 'Account' : 'Login'}
            </NavLink>
            {role === 'Admin' && (
              <NavLink to="/" end className={(s) => `${navClass(s)} text-rust-red!`}>Admin</NavLink>
            )}
          </nav>
        </div>
      </header>

      <main className="relative min-h-0 flex-1">
        <Outlet />
      </main>

      <footer className="h-11 shrink-0 bg-rust-black text-sm">
        <div className="mx-auto flex h-full max-w-7xl items-center px-4">
          <span className="heading text-lg text-white">Rust Web Panel</span>
          <span className="ml-auto text-rust-muted">
            Terms <span className="mx-1.5">|</span> Privacy Policy <span className="mx-1.5">|</span> Powered by ThePitereq
          </span>
        </div>
      </footer>
    </div>
  )
}

export function ComingSoonPage({ title }: { title: string }) {
  return (
    <div className="mx-auto max-w-7xl px-4 py-8">
      <h1 className="heading text-5xl text-white">{title}</h1>
      <p className="mt-3 text-rust-muted">Coming soon.</p>
    </div>
  )
}
