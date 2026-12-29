import { Link } from 'react-router-dom'

export default function Navbar({ onLogout }) {
  return (
    <nav className="flex gap-4 border-b border-gray-200 px-6 py-3">
      <strong className="mr-auto text-green-700">PharmaSmart</strong>
      <Link to="/">Dashboard</Link>
      <Link to="/profile">Profile</Link>
      <button onClick={onLogout}>Logout</button>
    </nav>
  )
}
