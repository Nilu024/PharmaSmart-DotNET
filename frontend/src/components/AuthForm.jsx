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
    <div className="grid min-h-screen bg-white lg:grid-cols-[1fr_0.9fr]">
      <section className="relative hidden overflow-hidden bg-gradient-to-br from-[#122638] via-[#124957] to-[#087e83] px-10 py-12 text-white lg:flex lg:flex-col lg:justify-between xl:px-16">
        <div className="pointer-events-none absolute -right-32 top-20 size-[28rem] rounded-full border-[60px] border-white/[0.04]" />
        <div className="relative">
          <div className="flex items-center gap-3">
            <span className="grid size-11 place-items-center rounded-xl bg-teal-300 text-xl font-black text-slate-900">P</span>
            <span className="text-xl font-bold tracking-tight">PharmaSmart</span>
          </div>
          <div className="mt-24 max-w-xl">
            <p className="text-xs font-semibold uppercase tracking-[0.22em] text-teal-200">Pharmacy operations, simplified</p>
            <h2 className="mt-5 text-4xl font-bold leading-tight tracking-tight xl:text-5xl">A clearer view of your pharmacy.</h2>
            <p className="mt-5 max-w-lg text-base leading-relaxed text-white/70">Bring inventory, billing and patient workflows together in one thoughtfully organized workspace.</p>
          </div>
        </div>
        <div className="relative grid max-w-xl grid-cols-3 gap-3">
          {[['01', 'Inventory'], ['02', 'Billing'], ['03', 'Care']].map(([number, label]) => (
            <div key={number} className="rounded-2xl border border-white/10 bg-white/[0.06] p-4 backdrop-blur">
              <p className="text-xs font-semibold text-teal-200">{number}</p>
              <p className="mt-2 text-sm font-semibold">{label}</p>
            </div>
          ))}
        </div>
      </section>
      <div className="grid min-h-screen place-items-center bg-surface px-4 py-10 sm:px-8">
        <form onSubmit={submit} className="w-full max-w-md space-y-5 rounded-3xl border border-slate-200/80 bg-white p-6 shadow-xl shadow-slate-900/[0.06] sm:p-9">
          <div className="lg:hidden">
            <span className="grid size-11 place-items-center rounded-xl bg-brand text-xl font-black text-white">P</span>
          </div>
          <div>
            <p className="text-sm font-semibold text-brand">{mode === 'login' ? 'Welcome back' : 'Get started'}</p>
            <h1 className="mt-2 text-3xl font-bold tracking-tight text-slate-900">{title}</h1>
            <p className="mt-2 text-sm leading-relaxed text-slate-500">{mode === 'login' ? 'Sign in to access your pharmacy workspace and day-to-day tools.' : 'Create your account to join the pharmacy workspace.'}</p>
          </div>
          {error && <p role="alert" className="rounded-xl border border-red-200 bg-red-50 p-3.5 text-sm text-red-700">{error}</p>}
          <div className="space-y-4">
            {fields.map(({ label, ...input }) => (
              <label key={input.name} className="block text-sm font-semibold text-slate-700">
                {label}
                <input {...input} required className="input" />
              </label>
            ))}
          </div>
          <button disabled={busy} className="btn">{busy ? 'Please wait…' : action}</button>
          <p className="border-t border-slate-100 pt-4 text-center text-sm text-slate-500">
            {footer.text} <Link to={footer.to} className="font-semibold text-brand hover:text-brand-dark hover:underline">{footer.link}</Link>
          </p>
        </form>
      </div>
    </div>
  )
}
