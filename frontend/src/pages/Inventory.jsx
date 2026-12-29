import { useEffect, useMemo, useState } from 'react'
import { api } from '../api/client'
import { useAuth } from '../auth/AuthContext'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 })

export default function Inventory() {
  const { user } = useAuth()
  const [batches, setBatches] = useState([])
  const [movements, setMovements] = useState([])
  const [search, setSearch] = useState('')
  const [selectedId, setSelectedId] = useState('')
  const [quantityDelta, setQuantityDelta] = useState('')
  const [reason, setReason] = useState('')
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const refresh = async () => {
    const [batchData, movementData] = await Promise.all([
      api(`/inventory/batches${search ? `?search=${encodeURIComponent(search)}` : ''}`),
      api('/inventory/movements')
    ])
    setBatches(batchData)
    setMovements(movementData)
  }

  useEffect(() => {
    let active = true
    Promise.all([api('/inventory/batches'), api('/inventory/movements')])
      .then(([batchData, movementData]) => {
        if (active) {
          setBatches(batchData)
          setMovements(movementData)
        }
      })
      .catch((err) => { if (active) setError(err.message) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [])

  const totals = useMemo(() => ({
    units: batches.reduce((sum, batch) => sum + batch.quantityOnHand, 0),
    value: batches.reduce((sum, batch) => sum + batch.quantityOnHand * batch.purchasePrice, 0)
  }), [batches])

  const submitAdjustment = async (event) => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      await api('/inventory/adjustments', {
        method: 'POST',
        body: { batchId: Number(selectedId), quantityDelta: Number(quantityDelta), reason }
      })
      setNotice('Stock adjustment recorded.')
      setQuantityDelta('')
      setReason('')
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Stock control</p>
        <h1 className="mt-1 text-3xl font-semibold">Inventory</h1>
        <p className="mt-1 text-slate-600">Batch-level quantities, expiry dates and stock valuation.</p>
      </header>

      <div className="grid gap-4 sm:grid-cols-2">
        <article className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">Available units</p><p className="mt-2 text-2xl font-semibold">{totals.units.toLocaleString()}</p></article>
        <article className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">Inventory value at cost</p><p className="mt-2 text-2xl font-semibold">{money.format(totals.value)}</p></article>
      </div>

      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      <section className="rounded-xl border border-slate-200 bg-white p-4">
        <div className="flex flex-wrap gap-2">
          <input className="input mt-0 max-w-lg" aria-label="Search inventory" placeholder="Search medicine or batch number" value={search} onChange={(event) => setSearch(event.target.value)} />
          <button type="button" className="rounded-md bg-brand px-4 py-2 font-medium text-white hover:bg-brand-dark" onClick={() => refresh().catch((err) => setError(err.message))}>Search</button>
        </div>
        <div className="mt-4 overflow-x-auto">
          {loading ? <p className="py-6 text-slate-500">Loading inventory…</p> : (
            <table className="w-full min-w-[850px] text-left text-sm">
              <thead className="bg-slate-50 text-slate-600">
                <tr>{['Medicine / batch', 'Expiry', 'Available', 'Reserved', 'Cost', 'MRP', 'Status'].map((head) => <th key={head} className="px-3 py-3 font-medium">{head}</th>)}</tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {batches.map((batch) => (
                  <tr key={batch.id}>
                    <td className="px-3 py-3"><p className="font-medium">{batch.medicineName}</p><p className="text-xs text-slate-500">{batch.batchNumber}</p></td>
                    <td className="px-3 py-3">{batch.expiryDate}</td>
                    <td className="px-3 py-3 font-medium">{batch.quantityOnHand}</td>
                    <td className="px-3 py-3">{batch.reservedQuantity}</td>
                    <td className="px-3 py-3">{money.format(batch.purchasePrice)}</td>
                    <td className="px-3 py-3">{money.format(batch.mrp)}</td>
                    <td className="px-3 py-3">{batch.status}</td>
                  </tr>
                ))}
                {!batches.length && <tr><td className="px-3 py-8 text-center text-slate-500" colSpan="7">No active batches yet. Receive stock through Purchases.</td></tr>}
              </tbody>
            </table>
          )}
        </div>
      </section>

      <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">Recent stock movements</h2>
        <table className="mt-3 w-full min-w-[900px] text-left text-sm">
          <thead className="bg-slate-50 text-slate-600"><tr>{['When', 'Medicine / batch', 'Movement', 'Change', 'Previous → new', 'Performed by', 'Reason'].map((head) => <th key={head} className="px-3 py-2 font-medium">{head}</th>)}</tr></thead>
          <tbody className="divide-y divide-slate-100">{movements.slice(0, 100).map((movement) => <tr key={movement.id}><td className="px-3 py-3">{new Date(movement.createdAt).toLocaleString()}</td><td className="px-3 py-3">{movement.medicineName}<span className="block text-xs text-slate-500">{movement.batchNumber}</span></td><td className="px-3 py-3">{movement.movementType}</td><td className="px-3 py-3">{movement.quantity}</td><td className="px-3 py-3">{movement.previousQuantity} → {movement.newQuantity}</td><td className="px-3 py-3">{movement.performedBy}</td><td className="max-w-56 truncate px-3 py-3" title={movement.reason || ''}>{movement.reason || '—'}</td></tr>)}</tbody>
          {!movements.length && <tfoot><tr><td className="px-3 py-6 text-center text-slate-500" colSpan="7">No stock movements have been recorded.</td></tr></tfoot>}
        </table>
      </section>

      {['Admin', 'Inventory Manager', 'Pharmacist'].includes(user.role) && <form onSubmit={submitAdjustment} className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 md:grid-cols-4">
        <div className="md:col-span-4"><h2 className="text-lg font-semibold">Manual stock adjustment</h2><p className="text-sm text-slate-500">Adjustments are permission-checked and recorded in the stock movement audit trail.</p></div>
        <label className="text-sm font-medium">Batch
          <select className="input" required value={selectedId} onChange={(event) => setSelectedId(event.target.value)}>
            <option value="">Select a batch</option>
            {batches.map((batch) => <option key={batch.id} value={batch.id}>{batch.medicineName} · {batch.batchNumber} · {batch.quantityOnHand}</option>)}
          </select>
        </label>
        <label className="text-sm font-medium">Quantity change (+/-)
          <input className="input" required type="number" step="0.001" value={quantityDelta} onChange={(event) => setQuantityDelta(event.target.value)} />
        </label>
        <label className="text-sm font-medium md:col-span-2">Reason
          <input className="input" required maxLength="500" value={reason} onChange={(event) => setReason(event.target.value)} placeholder="e.g. cycle count correction" />
        </label>
        <button className="btn md:col-span-4 md:w-auto" disabled={saving}>{saving ? 'Saving…' : 'Record adjustment'}</button>
      </form>}
    </div>
  )
}
