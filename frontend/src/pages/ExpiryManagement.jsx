import { useEffect, useState } from 'react'
import { api } from '../api/client'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 })

export default function ExpiryManagement() {
  const [report, setReport] = useState(null)
  const [actions, setActions] = useState([])
  const [days, setDays] = useState(90)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [savingId, setSavingId] = useState(null)

  const refresh = async () => {
    const [expiry, history] = await Promise.all([
      api(`/reports/expiry?days=${days}`),
      api('/expiry-actions')
    ])
    setReport(expiry)
    setActions(history)
  }

  useEffect(() => {
    let active = true
    Promise.all([api(`/reports/expiry?days=${days}`), api('/expiry-actions')])
      .then(([expiry, history]) => {
        if (active) {
          setReport(expiry)
          setActions(history)
        }
      })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [days])

  const recordAction = async (batch, event) => {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    setSavingId(batch.id)
    setError('')
    setNotice('')
    try {
      await api('/expiry-actions', {
        method: 'POST',
        body: {
          batchId: batch.id,
          actionType: values.get('actionType'),
          status: values.get('status'),
          remarks: values.get('remarks')
        }
      })
      setNotice(`Expiry action recorded for batch ${batch.batchNumber}.`)
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSavingId(null)
    }
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <p className="text-sm font-medium uppercase tracking-wide text-brand">Waste prevention</p>
          <h1 className="mt-1 text-3xl font-semibold">Expiry management</h1>
          <p className="mt-1 text-slate-600">Monitor at-risk batch quantities and document actions taken.</p>
        </div>
        <label className="text-sm font-medium">Expiry window
          <select className="input mt-1 w-40" value={days} onChange={(event) => setDays(Number(event.target.value))}>
            {[30, 60, 90, 180, 365].map((value) => <option key={value} value={value}>{value} days</option>)}
          </select>
        </label>
      </header>

      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      <div className="grid gap-4 sm:grid-cols-2">
        <article className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">Batches at risk</p><p className="mt-2 text-2xl font-semibold">{report?.batches.length ?? '—'}</p></article>
        <article className="rounded-xl border border-slate-200 bg-white p-5"><p className="text-sm text-slate-500">Value at risk (cost)</p><p className="mt-2 text-2xl font-semibold">{money.format(report?.totalValueAtRisk ?? 0)}</p></article>
      </div>

      <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
        <table className="w-full min-w-[980px] text-left text-sm">
          <thead className="bg-slate-50 text-slate-600"><tr>{['Medicine / batch', 'Expiry', 'Quantity', 'Value at risk', 'Status', 'Record action'].map((head) => <th key={head} className="px-3 py-3 font-medium">{head}</th>)}</tr></thead>
          <tbody className="divide-y divide-slate-100">
            {(report?.batches || []).map((batch) => (
              <tr key={`${batch.medicine}-${batch.batchNumber}`}>
                <td className="px-3 py-3"><p className="font-medium">{batch.medicine}</p><p className="text-xs text-slate-500">{batch.batchNumber}</p></td>
                <td className="px-3 py-3">{batch.expiryDate}</td>
                <td className="px-3 py-3">{batch.quantity}</td>
                <td className="px-3 py-3">{money.format(batch.valueAtRisk)}</td>
                <td className="px-3 py-3">{batch.status}</td>
                <td className="px-3 py-3">
                  <form onSubmit={(event) => recordAction(batch, event)} className="flex flex-wrap items-center gap-2">
                    <select className="rounded-md border border-slate-300 px-2 py-2" name="actionType" aria-label="Expiry action">
                      <option value="Discount">Discount</option><option value="SupplierReturn">Supplier return</option>
                      <option value="Transfer">Transfer</option><option value="WriteOff">Write-off</option>
                    </select>
                    <select className="rounded-md border border-slate-300 px-2 py-2" name="status" aria-label="Action status">
                      <option value="Planned">Planned</option><option value="Open">Open</option><option value="Completed">Completed</option>
                    </select>
                    <input className="w-36 rounded-md border border-slate-300 px-2 py-2" name="remarks" maxLength="500" placeholder="Remarks" />
                    <button className="rounded-md bg-brand px-3 py-2 text-white disabled:opacity-60" disabled={savingId === batch.id}>{savingId === batch.id ? 'Saving…' : 'Save'}</button>
                  </form>
                </td>
              </tr>
            ))}
            {!report?.batches?.length && <tr><td className="px-3 py-8 text-center text-slate-500" colSpan="6">No at-risk batches in this window.</td></tr>}
          </tbody>
        </table>
      </section>

      <section className="rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">Recorded actions</h2>
        <div className="mt-3 overflow-x-auto">
          <table className="w-full min-w-[700px] text-left text-sm">
            <thead className="text-slate-500"><tr>{['Medicine / batch', 'Action', 'Value', 'Status', 'Remarks'].map((head) => <th key={head} className="px-2 py-2 font-medium">{head}</th>)}</tr></thead>
            <tbody className="divide-y divide-slate-100">
              {actions.map((action) => <tr key={action.id}><td className="px-2 py-3">{action.medicineName} · {action.batchNumber}</td><td className="px-2 py-3">{action.actionType}</td><td className="px-2 py-3">{money.format(action.valueAtRisk)}</td><td className="px-2 py-3">{action.status}</td><td className="px-2 py-3">{action.remarks || '—'}</td></tr>)}
              {!actions.length && <tr><td className="px-2 py-5 text-slate-500" colSpan="5">No actions recorded yet.</td></tr>}
            </tbody>
          </table>
        </div>
      </section>
    </div>
  )
}
