import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 })

function Metric({ label, value, detail, tone = 'green' }) {
  const tones = {
    green: { accent: 'from-teal-500 to-emerald-400', icon: 'bg-teal-50 text-teal-800' },
    amber: { accent: 'from-amber-500 to-orange-400', icon: 'bg-amber-50 text-amber-800' },
    rose: { accent: 'from-rose-500 to-pink-400', icon: 'bg-rose-50 text-rose-800' },
    blue: { accent: 'from-sky-500 to-cyan-400', icon: 'bg-sky-50 text-sky-800' }
  }
  const { accent, icon } = tones[tone]
  return (
    <article className="relative overflow-hidden rounded-2xl border border-slate-200/80 bg-white p-5 shadow-sm shadow-slate-900/[0.02] transition hover:-translate-y-0.5 hover:shadow-md">
      <span className={`absolute inset-x-0 top-0 h-1 bg-gradient-to-r ${accent}`} />
      <div className="flex items-start justify-between gap-3">
        <div>
          <p className="text-sm font-medium text-slate-500">{label}</p>
          <p className="mt-3 text-2xl font-bold tracking-tight text-slate-900 sm:text-3xl">{value}</p>
        </div>
        <span className={`grid size-10 shrink-0 place-items-center rounded-xl ${icon} text-sm font-bold`} aria-hidden="true">
          {tone === 'amber' ? '!' : tone === 'rose' ? '↗' : tone === 'blue' ? '₹' : '✓'}
        </span>
      </div>
      <p className="mt-3 text-xs leading-relaxed text-slate-500">{detail}</p>
    </article>
  )
}

export default function Dashboard() {
  const { user } = useAuth()
  const [data, setData] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    let active = true
    api('/dashboard')
      .then((result) => { if (active) setData(result) })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [])

  const maxSales = Math.max(1, ...(data?.last7Days || []).map((day) => day.total))

  return (
    <div className="space-y-6">
      <section className="relative isolate overflow-hidden rounded-[28px] bg-gradient-to-br from-[#075d63] via-[#087e83] to-[#176a82] px-6 py-7 text-white shadow-lg shadow-teal-900/10 sm:px-8 sm:py-9">
        <div className="pointer-events-none absolute -right-10 -top-24 -z-10 size-72 rounded-full border-[36px] border-white/[0.06]" />
        <div className="pointer-events-none absolute -bottom-32 right-32 -z-10 size-56 rounded-full bg-teal-200/[0.08] blur-2xl" />
        <div className="flex flex-wrap items-end justify-between gap-5">
          <div className="max-w-2xl">
            <p className="text-xs font-semibold uppercase tracking-[0.2em] text-teal-100/80">Pharmacy overview</p>
            <h1 className="mt-3 text-3xl font-bold tracking-tight sm:text-4xl">Good day, {user.fullName}</h1>
            <p className="mt-2 max-w-xl text-sm leading-relaxed text-white/75 sm:text-base">Your daily view of sales, stock health and pharmacy operations.</p>
          </div>
          <Link to="/sales" className="inline-flex items-center gap-2 rounded-xl bg-white px-4 py-3 text-sm font-semibold text-brand-dark shadow-sm transition hover:-translate-y-0.5 hover:bg-teal-50">
            <span className="grid size-5 place-items-center rounded-md bg-teal-100 text-brand-dark" aria-hidden="true">+</span>
            Start a sale
          </Link>
        </div>
      </section>

      {error && <p role="alert" className="rounded-xl border border-red-200 bg-red-50 p-3.5 text-sm text-red-700">{error}</p>}

      <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <Metric label="Sales today" value={data ? money.format(data.todaySales) : '—'} detail={`${data?.todayTransactions ?? 0} completed bills`} />
        <Metric label="Low stock" value={data?.lowStockCount ?? '—'} detail="Medicines at or below reorder level" tone="amber" />
        <Metric label="Expiry watch" value={data?.expiringBatchCount ?? '—'} detail="Batches expiring within 30 days or overdue" tone="rose" />
        <Metric label="Stock value" value={data ? money.format(data.inventoryValue) : '—'} detail="Available stock at purchase price" tone="blue" />
      </section>

      <section className="grid gap-5 xl:grid-cols-[1.35fr_1fr]">
        <article className="rounded-2xl border border-slate-200/80 bg-white p-5 shadow-sm shadow-slate-900/[0.02] sm:p-6">
          <div className="flex items-center justify-between gap-4">
            <div>
              <h2 className="text-lg font-semibold">Sales trend</h2>
              <p className="text-sm text-slate-500">Completed sales for the last seven days</p>
            </div>
            <Link to="/reports" className="text-sm font-medium text-brand hover:underline">View reports</Link>
          </div>
          <div className="mt-6 grid h-48 grid-cols-7 items-end gap-2 sm:gap-3">
            {(data?.last7Days || []).map((day) => (
              <div key={day.date} className="flex h-full flex-col items-center justify-end gap-2">
                <span className="text-[10px] text-slate-500 sm:text-xs">{money.format(day.total)}</span>
                <div className="w-full max-w-12 rounded-t-lg bg-gradient-to-t from-brand to-teal-400 transition-all" style={{ height: `${Math.max(4, (day.total / maxSales) * 100)}%` }} />
                <span className="text-xs text-slate-500">{new Date(`${day.date}T00:00:00`).toLocaleDateString(undefined, { weekday: 'short' })}</span>
              </div>
            ))}
            {!data?.last7Days?.length && <p className="col-span-7 self-center text-center text-sm text-slate-500">No completed sales recorded yet.</p>}
          </div>
        </article>

        <article className="rounded-2xl border border-slate-200/80 bg-white p-5 shadow-sm shadow-slate-900/[0.02] sm:p-6">
          <div className="flex items-center justify-between gap-4">
            <div>
              <h2 className="text-lg font-semibold">Recent bills</h2>
              <p className="text-sm text-slate-500">Latest activity</p>
            </div>
            <Link to="/sales" className="text-sm font-medium text-brand hover:underline">Open billing</Link>
          </div>
          <div className="mt-4 divide-y divide-slate-100">
            {(data?.recentSales || []).map((sale) => (
              <div key={sale.id} className="flex items-center justify-between gap-3 py-3">
                <div className="min-w-0">
                  <p className="truncate font-medium">{sale.invoiceNumber}</p>
                  <p className="text-sm text-slate-500">{sale.customer} · {new Date(sale.saleDate).toLocaleString()}</p>
                </div>
                <p className="shrink-0 font-semibold">{money.format(sale.grandTotal)}</p>
              </div>
            ))}
            {!data?.recentSales?.length && <p className="py-8 text-center text-sm text-slate-500">No bills recorded yet.</p>}
          </div>
        </article>
      </section>

      <section className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Link className="group rounded-2xl border border-slate-200/80 bg-white p-4 shadow-sm transition hover:-translate-y-0.5 hover:border-teal-200 hover:shadow-md" to="/inventory"><span className="text-xs font-semibold uppercase tracking-wide text-slate-400">Stock control</span><span className="mt-1 flex items-center justify-between font-semibold text-slate-800">Manage inventory <span className="text-brand transition group-hover:translate-x-1">→</span></span></Link>
        {['Admin', 'Inventory Manager'].includes(user.role) && <Link className="group rounded-2xl border border-slate-200/80 bg-white p-4 shadow-sm transition hover:-translate-y-0.5 hover:border-teal-200 hover:shadow-md" to="/purchases"><span className="text-xs font-semibold uppercase tracking-wide text-slate-400">Supply chain</span><span className="mt-1 flex items-center justify-between font-semibold text-slate-800">Receive a purchase <span className="text-brand transition group-hover:translate-x-1">→</span></span></Link>}
        <Link className="group rounded-2xl border border-slate-200/80 bg-white p-4 shadow-sm transition hover:-translate-y-0.5 hover:border-teal-200 hover:shadow-md" to="/prescriptions"><span className="text-xs font-semibold uppercase tracking-wide text-slate-400">Patient care</span><span className="mt-1 flex items-center justify-between font-semibold text-slate-800">Prescriptions <span className="text-brand transition group-hover:translate-x-1">→</span></span></Link>
        <Link className="group rounded-2xl border border-slate-200/80 bg-white p-4 shadow-sm transition hover:-translate-y-0.5 hover:border-teal-200 hover:shadow-md" to="/notifications"><span className="text-xs font-semibold uppercase tracking-wide text-slate-400">Needs attention</span><span className="mt-1 flex items-center justify-between font-semibold text-slate-800">Notifications <span className="rounded-full bg-teal-50 px-2 py-0.5 text-xs text-brand">{data?.unreadNotifications ?? 0}</span></span></Link>
      </section>
    </div>
  )
}
