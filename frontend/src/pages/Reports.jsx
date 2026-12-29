import { useState } from 'react'
import { api, TOKEN_KEY } from '../api/client'
import { useAuth } from '../auth/AuthContext'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 })
const today = new Date().toISOString().slice(0, 10)
const monthStart = `${today.slice(0, 8)}01`

export default function Reports() {
  const { user } = useAuth()
  const [kind, setKind] = useState('sales')
  const [from, setFrom] = useState(monthStart)
  const [to, setTo] = useState(today)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)
  const reportOptions = [
    { value: 'sales', label: 'Sales' },
    { value: 'profit', label: 'Estimated profit', roles: ['Admin', 'Inventory Manager'] },
    { value: 'purchases', label: 'Purchases', roles: ['Admin', 'Inventory Manager'] },
    { value: 'inventory', label: 'Inventory valuation', roles: ['Admin', 'Inventory Manager'] },
    { value: 'expiry', label: 'Expiry and value at risk', roles: ['Admin', 'Inventory Manager', 'Pharmacist'] }
  ].filter((option) => !option.roles || option.roles.includes(user.role))

  const runReport = async (event) => {
    event.preventDefault()
    setLoading(true)
    setError('')
    try {
      const path = kind === 'expiry'
        ? '/reports/expiry?days=90'
        : kind === 'inventory'
          ? '/reports/inventory'
          : `/reports/${kind}?from=${from}&to=${to}`
      setData(await api(path))
    } catch (err) {
      setError(err.message)
      setData(null)
    } finally {
      setLoading(false)
    }
  }

  const exportSales = async () => {
    try {
      const response = await fetch(`/api/reports/sales.csv?from=${from}&to=${to}`, {
        headers: { Authorization: `Bearer ${localStorage.getItem(TOKEN_KEY)}` }
      })
      if (!response.ok) throw new Error('Unable to export sales report.')
      const url = URL.createObjectURL(await response.blob())
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = `pharmasmart-sales-${from}-${to}.csv`
      anchor.click()
      URL.revokeObjectURL(url)
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Business analytics</p>
        <h1 className="mt-1 text-3xl font-semibold">Reports & analytics</h1>
        <p className="mt-1 text-slate-600">Sales, profit, purchasing, inventory and expiry summaries based on recorded transactions.</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}

      <form onSubmit={runReport} className="flex flex-wrap items-end gap-3 rounded-xl border border-slate-200 bg-white p-5">
        <label className="text-sm font-medium">Report
          <select className="input" value={kind} onChange={(event) => { setKind(event.target.value); setData(null) }}>{reportOptions.map((option) => <option key={option.value} value={option.value}>{option.label}</option>)}</select>
        </label>
        {kind !== 'expiry' && kind !== 'inventory' && <>
          <label className="text-sm font-medium">From<input className="input" type="date" required value={from} onChange={(event) => setFrom(event.target.value)} /></label>
          <label className="text-sm font-medium">To<input className="input" type="date" required value={to} onChange={(event) => setTo(event.target.value)} /></label>
        </>}
        <button className="btn w-auto" disabled={loading}>{loading ? 'Loading…' : 'Run report'}</button>
        {kind === 'sales' && data && <button type="button" className="rounded-md border border-slate-300 px-4 py-2 font-medium hover:border-brand" onClick={exportSales}>Download CSV</button>}
      </form>

      {kind === 'sales' && data && <section className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {[['Transactions', data.transactions], ['Subtotal', money.format(data.subtotal)], ['Discounts', money.format(data.discounts)], ['Net total incl. tax', money.format(data.total)]].map(([label, value]) => <article key={label} className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">{label}</p><p className="mt-2 text-2xl font-semibold">{value}</p></article>)}
        </div>
        <article className="rounded-xl border border-slate-200 bg-white p-5"><h2 className="font-semibold">Top-selling medicines</h2><div className="mt-3 divide-y divide-slate-100">{data.topMedicines.map((item) => <div key={item.medicine} className="flex justify-between gap-3 py-3 text-sm"><span>{item.medicine} · {item.quantity} units</span><strong>{money.format(item.revenue)}</strong></div>)}{!data.topMedicines.length && <p className="py-4 text-slate-500">No sales in this date range.</p>}</div></article>
      </section>}

      {kind === 'purchases' && data && <section className="rounded-xl border border-slate-200 bg-white p-5"><div className="flex justify-between"><h2 className="font-semibold">Purchase orders</h2><strong>{money.format(data.total)}</strong></div><div className="mt-3 overflow-x-auto"><table className="w-full min-w-[600px] text-left text-sm"><thead className="bg-slate-50"><tr>{['Order', 'Supplier', 'Date', 'Amount', 'Status'].map((head) => <th key={head} className="px-3 py-2">{head}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{data.orders.map((order) => <tr key={order.orderNumber}><td className="px-3 py-3">{order.orderNumber}</td><td className="px-3 py-3">{order.supplier}</td><td className="px-3 py-3">{order.orderDate}</td><td className="px-3 py-3">{money.format(order.totalAmount)}</td><td className="px-3 py-3">{order.status}</td></tr>)}</tbody></table></div></section>}

      {kind === 'profit' && data && <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
        {[['Gross sales incl. tax', data.grossSalesInclTax], ['Tax collected', data.taxCollected], ['Refunds', data.refunds], ['Revenue excluding tax', data.revenueExcludingTax], ['Cost of goods sold (net of restocked returns)', data.costOfGoodsSold], ['Estimated gross profit', data.estimatedGrossProfit]].map(([label, value]) => <article key={label} className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">{label}</p><p className="mt-2 text-2xl font-semibold">{money.format(value)}</p></article>)}
      </section>}

      {kind === 'inventory' && data && <section className="space-y-4">
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
          {[['Medicines with stock', data.medicineCount], ['Low-stock medicines', data.lowStockCount], ['Stock at cost', money.format(data.totalCostValue)], ['Stock at retail', money.format(data.totalRetailValue)]].map(([label, value]) => <article key={label} className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">{label}</p><p className="mt-2 text-2xl font-semibold">{value}</p></article>)}
        </div>
        <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5"><h2 className="font-semibold">On-hand inventory</h2><table className="mt-3 w-full min-w-[650px] text-left text-sm"><thead className="bg-slate-50"><tr>{['Medicine', 'Quantity', 'Reorder level', 'Batches', 'Cost value', 'Retail value'].map((head) => <th key={head} className="px-3 py-2">{head}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{data.medicines.map((item) => <tr key={item.medicineId}><td className="px-3 py-3">{item.medicine}</td><td className="px-3 py-3">{item.quantity}</td><td className="px-3 py-3">{item.reorderLevel}</td><td className="px-3 py-3">{item.batches}</td><td className="px-3 py-3">{money.format(item.costValue)}</td><td className="px-3 py-3">{money.format(item.retailValue)}</td></tr>)}</tbody></table></section>
      </section>}

      {kind === 'expiry' && data && <section className="rounded-xl border border-slate-200 bg-white p-5"><div className="flex justify-between"><h2 className="font-semibold">Expiry exposure · next {data.days} days</h2><strong>{money.format(data.totalValueAtRisk)}</strong></div><div className="mt-3 overflow-x-auto"><table className="w-full min-w-[600px] text-left text-sm"><thead className="bg-slate-50"><tr>{['Medicine / batch', 'Expiry', 'Quantity', 'Cost value', 'Status'].map((head) => <th key={head} className="px-3 py-2">{head}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{data.batches.map((batch) => <tr key={`${batch.medicine}-${batch.batchNumber}`}><td className="px-3 py-3">{batch.medicine} · {batch.batchNumber}</td><td className="px-3 py-3">{batch.expiryDate}</td><td className="px-3 py-3">{batch.quantity}</td><td className="px-3 py-3">{money.format(batch.valueAtRisk)}</td><td className="px-3 py-3">{batch.status}</td></tr>)}</tbody></table></div></section>}
    </div>
  )
}
