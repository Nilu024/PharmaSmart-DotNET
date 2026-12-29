import { NavLink, Outlet } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

// Add new pages here (and a matching route in App.jsx)
const links = [
  { to: '/', label: 'Dashboard' },
  { to: '/medicines', label: 'Medicines' },
  { to: '/profile', label: 'Profile' }
]

export default function Layout() {
  const { user, logout } = useAuth()
  return (
    <div className="min-h-screen md:flex">
      <aside className="flex flex-wrap items-center gap-2 bg-brand-dark p-4 text-white md:w-60 md:flex-col md:items-stretch">
        <span className="mr-auto text-xl font-bold md:mb-6 md:mr-0">PharmaSmart</span>
        <nav className="flex gap-1 md:flex-col">
          {links.map(({ to, label }) => (
            <NavLink key={to} to={to} end
              className={({ isActive }) =>
                `rounded-md px-3 py-2 ${isActive ? 'bg-white text-brand-dark' : 'hover:bg-white/10'}`}>
              {label}
            </NavLink>
          ))}
        </nav>
        <button onClick={logout} className="rounded-md px-3 py-2 text-left hover:bg-white/10 md:mt-auto">
          Log out
        </button>
      </aside>
      <div className="flex-1">
        <header className="border-b border-slate-200 bg-white px-6 py-4 text-right">{user.fullName}</header>
        <main className="p-6"><Outlet /></main>
      </div>
    </div>
  )
}
