import { useState } from 'react'
import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

const links = [
  { to: '/', label: 'Dashboard', end: true },
  { to: '/medicines', label: 'Medicine catalogue' },
  { to: '/inventory', label: 'Inventory' },
  { to: '/suppliers', label: 'Suppliers', roles: ['Admin', 'Inventory Manager'] },
  { to: '/purchases', label: 'Purchases', roles: ['Admin', 'Inventory Manager'] },
  { to: '/sales', label: 'Sales & billing' },
  { to: '/expiry', label: 'Expiry management', roles: ['Admin', 'Inventory Manager', 'Pharmacist'] },
  { to: '/prescriptions', label: 'Prescriptions' },
  { to: '/compliance', label: 'Compliance register', roles: ['Admin', 'Pharmacist'] },
  { to: '/alternatives', label: 'Generic alternatives' },
  { to: '/reports', label: 'Reports' },
  { to: '/notifications', label: 'Notifications' },
  { to: '/admin', label: 'Administration', roles: ['Admin'] },
  { to: '/profile', label: 'My profile' }
]

function Brand() {
  return (
    <div className="flex items-center gap-3">
      <span className="grid size-10 place-items-center rounded-xl bg-teal-300 text-lg font-black text-slate-900">P</span>
      <div>
        <span className="block text-lg font-bold leading-tight tracking-tight">PharmaSmart</span>
        <span className="text-xs text-white/55">Pharmacy workspace</span>
      </div>
    </div>
  )
}

export default function Layout() {
  const { user, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)
  const visibleLinks = links.filter(({ roles }) => !roles || roles.includes(user.role))
  const initials = user.fullName.split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase()

  const nav = (
    <nav aria-label="Main navigation" className="space-y-1">
      {visibleLinks.map(({ to, label, end }) => (
        <NavLink key={to} to={to} end={end}
          onClick={() => setMobileOpen(false)}
          className={({ isActive }) =>
            `group flex items-center gap-3 rounded-xl px-3 py-2.5 text-sm font-medium transition ${
              isActive
                ? 'bg-white/10 text-white shadow-sm ring-1 ring-white/10'
                : 'text-slate-300 hover:bg-white/[0.06] hover:text-white'
            }`}
        >
          {({ isActive }) => (
            <>
              <span className={`h-5 w-1 rounded-full transition ${isActive ? 'bg-teal-300' : 'bg-transparent group-hover:bg-white/20'}`} />
              <span className="flex-1 rounded-lg px-1 py-0.5">{label}</span>
            </>
          )}
        </NavLink>
      ))}
    </nav>
  )

  return (
    <div className="min-h-screen bg-surface text-ink md:pl-[264px]">
      <aside className="fixed inset-y-0 left-0 z-30 hidden w-[264px] flex-col bg-[#122638] px-4 py-6 text-white shadow-xl shadow-slate-900/10 md:flex">
        <div className="px-2 pb-8"><Brand /></div>
        <p className="mb-3 px-3 text-[11px] font-semibold uppercase tracking-[0.18em] text-slate-500">Workspace</p>
        <div className="min-h-0 flex-1 overflow-y-auto">{nav}</div>
        <div className="mt-5 border-t border-white/10 pt-4">
          <div className="flex items-center gap-3 rounded-xl bg-white/[0.06] p-3">
            <span className="grid size-9 shrink-0 place-items-center rounded-full bg-teal-300/15 text-sm font-bold text-teal-200">{initials}</span>
            <div className="min-w-0 flex-1">
              <p className="truncate text-sm font-semibold">{user.fullName}</p>
              <p className="truncate text-xs text-slate-400">{user.role}</p>
            </div>
            <button type="button" onClick={logout} className="rounded-lg px-2 py-1 text-xs text-slate-300 transition hover:bg-white/10 hover:text-white" aria-label="Log out">Exit</button>
          </div>
        </div>
      </aside>

      <div className="min-h-screen">
        <header className="sticky top-0 z-20 border-b border-slate-200/80 bg-white/90 px-4 py-3 backdrop-blur-xl sm:px-6 lg:px-8">
          <div className="flex min-h-10 items-center justify-between gap-4">
            <div className="flex items-center gap-3 md:hidden">
              <span className="grid size-9 place-items-center rounded-xl bg-brand text-base font-black text-white">P</span>
              <span className="font-bold tracking-tight">PharmaSmart</span>
            </div>
            <div className="hidden md:block">
              <p className="text-xs font-medium uppercase tracking-[0.16em] text-slate-400">Pharmacy operations</p>
              <p className="text-sm font-semibold text-slate-700">Workspace overview</p>
            </div>
            <div className="flex items-center gap-3">
              <div className="hidden text-right sm:block">
                <p className="text-sm font-semibold leading-tight">{user.fullName}</p>
                <p className="mt-0.5 text-xs text-slate-500">{user.role}</p>
              </div>
              <span className="hidden size-9 place-items-center rounded-full bg-teal-50 text-sm font-bold text-brand sm:grid">{initials}</span>
              <button type="button" onClick={() => setMobileOpen((open) => !open)}
                className="grid size-10 place-items-center rounded-xl border border-slate-200 text-slate-700 transition hover:bg-slate-50 md:hidden"
                aria-label={mobileOpen ? 'Close navigation' : 'Open navigation'} aria-expanded={mobileOpen}>
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" className="size-5" aria-hidden="true">
                  {mobileOpen ? <path d="m6 6 12 12M18 6 6 18" /> : <path d="M4 7h16M4 12h16M4 17h16" />}
                </svg>
              </button>
            </div>
          </div>
          {mobileOpen && (
            <div className="absolute inset-x-0 top-full border-b border-slate-200 bg-[#122638] px-4 py-4 text-white shadow-xl md:hidden">
              <div className="max-h-[calc(100dvh-8rem)] overflow-y-auto">{nav}</div>
              <div className="mt-3 border-t border-white/10 pt-3">
                <p className="px-3 pb-2 text-sm text-slate-300">{user.fullName} · {user.role}</p>
                <button type="button" onClick={logout} className="w-full rounded-xl px-3 py-2.5 text-left text-sm font-medium text-slate-200 hover:bg-white/10">Log out</button>
              </div>
            </div>
          )}
        </header>
        <main className="mx-auto w-full max-w-[1680px] px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
          <Outlet />
        </main>
      </div>
    </div>
  )
}
