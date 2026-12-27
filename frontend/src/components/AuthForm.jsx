import { useState } from 'react'
import { Link } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'

export default function AuthForm({ mode, title, fields, action, footer }) {
  const { signIn } = useAuth()
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)

  const submit = async (e) => {
    e.preventDefault()
    setError('')
    setBusy(true)
    try {
      await signIn(mode, Object.fromEntries(new FormData(e.target)))
    } catch (err) {
      setError(err.message)
      setBusy(false)
    }
  }

  return (
    <div className="grid min-h-screen place-items-center p-4">
      <form onSubmit={submit} className="w-full max-w-sm space-y-4 rounded-xl border border-slate-200 bg-white p-8">
        <p className="font-bold text-brand">PharmaSmart</p>
        <h1 className="text-2xl font-bold">{title}</h1>
        {error && <p role="alert" className="rounded-md bg-red-50 p-3 text-sm text-red-700">{error}</p>}
        {fields.map(({ label, ...input }) => (
          <label key={input.name} className="block text-sm font-medium">
            {label}
            <input {...input} required className="input" />
          </label>
        ))}
        <button disabled={busy} className="btn">{busy ? 'Please wait…' : action}</button>
        <p className="text-sm">
          {footer.text} <Link to={footer.to} className="font-medium text-brand underline">{footer.link}</Link>
        </p>
      </form>
    </div>
  )
}
