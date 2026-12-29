import { useEffect, useState } from 'react'
import { api } from '../api/client'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 })

export default function GenericAlternatives() {
  const [medicines, setMedicines] = useState([])
  const [medicineId, setMedicineId] = useState('')
  const [alternatives, setAlternatives] = useState([])
  const [error, setError] = useState('')
  const [loading, setLoading] = useState(false)

  useEffect(() => {
    api('/medicines')
      .then((items) => setMedicines(items.filter((item) => item.status === 'Active')))
      .catch((err) => setError(err.message))
  }, [])

  const search = async (event) => {
    event.preventDefault()
    if (!medicineId) return
    setLoading(true)
    setError('')
    try {
      setAlternatives(await api(`/medicines/${medicineId}/alternatives`))
    } catch (err) {
      setError(err.message)
    } finally {
      setLoading(false)
    }
  }

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Composition matching</p>
        <h1 className="mt-1 text-3xl font-semibold">Generic alternatives</h1>
        <p className="mt-1 text-slate-600">Find catalogue medicines with the same active ingredient strengths and dosage form.</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      <form onSubmit={search} className="flex flex-wrap items-end gap-3 rounded-xl border border-slate-200 bg-white p-5">
        <label className="min-w-64 flex-1 text-sm font-medium">Medicine
          <select className="input" required value={medicineId} onChange={(event) => setMedicineId(event.target.value)}>
            <option value="">Select a medicine</option>{medicines.map((item) => <option key={item.id} value={item.id}>{item.name} · {item.strength} · {item.dosageForm}</option>)}
          </select>
        </label>
        <button className="btn w-auto" disabled={loading}>{loading ? 'Comparing…' : 'Find alternatives'}</button>
      </form>

      <section className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        {alternatives.map((item) => <article key={item.id} className="rounded-xl border border-slate-200 bg-white p-5">
          <div className="flex items-start justify-between gap-3"><h2 className="font-semibold">{item.name}</h2><span className="rounded-full bg-emerald-50 px-2 py-1 text-xs text-emerald-800">Composition match</span></div>
          <p className="mt-1 text-sm text-slate-500">{item.brandName} · {item.strength} · {item.dosageForm}</p>
          <p className="mt-4 text-xl font-semibold">{money.format(item.unitPrice)} <span className="text-sm font-normal text-slate-500">base unit</span></p>
          <ul className="mt-3 list-disc pl-5 text-sm text-slate-600">{item.ingredients.map((ingredient, index) => <li key={`${ingredient.name}-${index}`}>{ingredient.name} · {ingredient.strength} {ingredient.strengthUnit}</li>)}</ul>
        </article>)}
        {alternatives.length === 0 && medicineId && !loading && <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-600 md:col-span-2 xl:col-span-3">No exact composition matches found. Only identical ingredient strengths and dosage forms are suggested.</p>}
      </section>
    </div>
  )
}
