import { useAuth } from '../auth/AuthContext'

export default function Dashboard() {
  const { user } = useAuth()
  return (
    <>
      <h1 className="text-2xl font-bold">Welcome, {user.fullName}</h1>
      <p className="mt-2 text-slate-600">Your project’s modules go here.</p>
    </>
  )
}
