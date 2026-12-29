import { useEffect, useState } from 'react'
import { api, TOKEN_KEY } from '../api/client'
import { useAuth } from '../auth/AuthContext'

const blankPrescription = () => ({
  customerId: '', prescriptionNumber: '', doctorName: '', doctorRegistrationNumber: '',
  prescriptionDate: new Date().toISOString().slice(0, 10), medicineId: '', quantity: '',
  dosageInstructions: '', duration: ''
})

export default function PrescriptionManagement() {
  const { user } = useAuth()
  const [customers, setCustomers] = useState([])
  const [medicines, setMedicines] = useState([])
  const [prescriptions, setPrescriptions] = useState([])
  const [form, setForm] = useState(blankPrescription)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [saving, setSaving] = useState(false)
  const canVerify = ['Admin', 'Pharmacist'].includes(user.role)

  const refresh = async () => {
    const [customerData, medicineData, prescriptionData] = await Promise.all([
      api('/customers'), api('/medicines'), api('/prescriptions')
    ])
    setCustomers(customerData)
    setMedicines(medicineData.filter((medicine) => medicine.status === 'Active'))
    setPrescriptions(prescriptionData)
  }

  useEffect(() => {
    let active = true
    Promise.all([api('/customers'), api('/medicines'), api('/prescriptions')])
      .then(([customerData, medicineData, prescriptionData]) => {
        if (active) {
          setCustomers(customerData)
          setMedicines(medicineData.filter((medicine) => medicine.status === 'Active'))
          setPrescriptions(prescriptionData)
        }
      })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [])

  const create = async (event) => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      await api('/prescriptions', {
        method: 'POST',
        body: {
          customerId: Number(form.customerId),
          prescriptionNumber: form.prescriptionNumber,
          doctorName: form.doctorName,
          doctorRegistrationNumber: form.doctorRegistrationNumber || null,
          prescriptionDate: form.prescriptionDate,
          items: [{
            medicineId: Number(form.medicineId),
            quantity: Number(form.quantity),
            dosageInstructions: form.dosageInstructions || null,
            duration: form.duration || null
          }]
        }
      })
      setForm(blankPrescription())
      setNotice('Prescription recorded and queued for pharmacist verification.')
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const verify = async (prescription, status) => {
    const reason = status === 'Rejected' ? window.prompt('Reason for rejection:') : ''
    if (status === 'Rejected' && !reason?.trim()) return
    setError('')
    setNotice('')
    try {
      await api(`/prescriptions/${prescription.id}/verification`, {
        method: 'PUT',
        body: { status, reason: reason || null }
      })
      setNotice(`Prescription ${status.toLowerCase()}.`)
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const upload = async (prescription, file) => {
    if (!file) return
    const data = new FormData()
    data.append('document', file)
    setError('')
    setNotice('')
    try {
      await api(`/prescriptions/${prescription.id}/document`, { method: 'POST', body: data })
      setNotice(`Document attached to ${prescription.prescriptionNumber}.`)
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const download = async (prescription) => {
    try {
      const response = await fetch(`/api/prescriptions/${prescription.id}/document`, {
        headers: { Authorization: `Bearer ${localStorage.getItem(TOKEN_KEY)}` }
      })
      if (!response.ok) throw new Error('Unable to download this prescription document.')
      const url = URL.createObjectURL(await response.blob())
      const anchor = document.createElement('a')
      anchor.href = url
      anchor.download = prescription.documentPath || 'prescription'
      anchor.click()
      URL.revokeObjectURL(url)
    } catch (err) {
      setError(err.message)
    }
  }

  const field = (name, label, options = {}) => (
    <label key={name} className="text-sm font-medium">{label}
      {options.choices ? (
        <select className="input" required={options.required !== false} value={form[name]} onChange={(event) => setForm((current) => ({ ...current, [name]: event.target.value }))}>
          <option value="">Select {label.toLowerCase()}</option>{options.choices.map((item) => <option key={item.id} value={item.id}>{item.label}</option>)}
        </select>
      ) : <input className="input" required={options.required !== false} type={options.type || 'text'} maxLength={options.maxLength || 150} value={form[name]} onChange={(event) => setForm((current) => ({ ...current, [name]: event.target.value }))} />}
    </label>
  )

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Safe dispensing</p>
        <h1 className="mt-1 text-3xl font-semibold">Prescription management</h1>
        <p className="mt-1 text-slate-600">Record prescriber details, store documents privately and verify before restricted dispensing.</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      <form onSubmit={create} className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2 xl:grid-cols-4">
        <h2 className="text-lg font-semibold sm:col-span-2 xl:col-span-4">Record prescription</h2>
        {field('customerId', 'Customer', { choices: customers.map((customer) => ({ id: customer.id, label: customer.customerName })) })}
        {field('prescriptionNumber', 'Prescription number')}
        {field('doctorName', 'Doctor / prescriber')}
        {field('doctorRegistrationNumber', 'Registration number', { required: false })}
        {field('prescriptionDate', 'Prescription date', { type: 'date' })}
        {field('medicineId', 'Medicine', { choices: medicines.map((medicine) => ({ id: medicine.id, label: `${medicine.name} · ${medicine.strength}` })) })}
        {field('quantity', 'Prescribed base quantity', { type: 'number' })}
        {field('duration', 'Duration', { required: false })}
        <label className="text-sm font-medium sm:col-span-2 xl:col-span-4">Dosage instructions
          <textarea className="input min-h-20" maxLength="2000" value={form.dosageInstructions} onChange={(event) => setForm((current) => ({ ...current, dosageInstructions: event.target.value }))} />
        </label>
        <button className="btn sm:col-span-2 xl:col-span-4 xl:w-auto" disabled={saving}>{saving ? 'Saving…' : 'Save prescription'}</button>
      </form>

      <section className="space-y-4">
        <h2 className="text-xl font-semibold">Prescription records</h2>
        {prescriptions.map((prescription) => (
          <article key={prescription.id} className="rounded-xl border border-slate-200 bg-white p-5">
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div><h3 className="font-semibold">{prescription.prescriptionNumber}</h3><p className="text-sm text-slate-500">{prescription.customerName} · Dr. {prescription.doctorName} · {prescription.prescriptionDate}</p></div>
              <span className={`rounded-full px-3 py-1 text-xs font-medium ${prescription.verificationStatus === 'Verified' ? 'bg-green-50 text-green-800' : prescription.verificationStatus === 'Rejected' ? 'bg-red-50 text-red-700' : 'bg-amber-50 text-amber-800'}`}>{prescription.verificationStatus}</span>
            </div>
            <ul className="mt-3 list-disc pl-5 text-sm">{prescription.items.map((item, index) => <li key={`${item.medicineId}-${index}`}>{item.medicineName} · {item.prescribedQuantity} · {item.dosageInstructions || 'No directions entered'}</li>)}</ul>
            <div className="mt-4 flex flex-wrap items-center gap-3">
              <label className="cursor-pointer rounded-md border border-slate-300 px-3 py-2 text-sm font-medium hover:border-brand">Upload PDF / image<input className="sr-only" type="file" accept=".pdf,.jpg,.jpeg,.png" onChange={(event) => upload(prescription, event.target.files?.[0])} /></label>
              {prescription.documentPath && <button type="button" className="text-sm font-medium text-brand hover:underline" onClick={() => download(prescription)}>Download document</button>}
              {canVerify && prescription.verificationStatus === 'Pending' && <>
                <button type="button" className="rounded-md bg-brand px-3 py-2 text-sm font-medium text-white" onClick={() => verify(prescription, 'Verified')}>Verify</button>
                <button type="button" className="rounded-md border border-red-300 px-3 py-2 text-sm font-medium text-red-700" onClick={() => verify(prescription, 'Rejected')}>Reject</button>
              </>}
            </div>
          </article>
        ))}
        {!prescriptions.length && <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-500">No prescriptions recorded yet.</p>}
      </section>
    </div>
  )
}
