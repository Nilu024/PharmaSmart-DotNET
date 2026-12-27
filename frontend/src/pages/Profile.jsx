import { useAuth } from '../auth/AuthContext'

export default function Profile() {
  const { user } = useAuth()
  return (
    <>
      <h1 className="text-2xl font-bold">Profile</h1>
      <dl className="mt-4 max-w-md space-y-3 rounded-lg border border-slate-200 bg-white p-6">
        {[['Name', user.fullName], ['Email', user.email], ['Role', user.role]].map(([k, v]) => (
          <div key={k}>
            <dt className="text-sm text-slate-500">{k}</dt>
            <dd className="font-medium">{v}</dd>
          </div>
        ))}
      </dl>
    </>
  )
}
