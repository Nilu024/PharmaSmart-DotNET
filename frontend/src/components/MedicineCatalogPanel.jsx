import { useEffect, useState } from 'react'
import { api } from '../api/client'

const catalogs = {
  categories: {
    title: 'Medicine categories',
    fields: [
      { name: 'name', label: 'Category name', required: true, minLength: 2, maxLength: 100 },
      { name: 'description', label: 'Description', type: 'textarea', maxLength: 300 },
      { name: 'isActive', label: 'Status', type: 'select', required: true, options: [{ label: 'Active', value: true }, { label: 'Inactive', value: false }] }
    ]
  },
  manufacturers: {
    title: 'Manufacturers',
    fields: [
      { name: 'name', label: 'Manufacturer name', required: true, minLength: 2, maxLength: 150 },
      { name: 'contactPerson', label: 'Contact person', required: true, minLength: 2, maxLength: 100 },
      { name: 'phone', label: 'Phone', type: 'tel', required: true, maxLength: 30, pattern: '^(?=(?:\\D*\\d){7,15}\\D*$)\\+?[0-9\\s().-]{7,30}$', title: 'Enter 7–15 digits, optionally formatted with + ( ) . or -' },
      { name: 'email', label: 'Email', type: 'email', required: true, maxLength: 200 },
      { name: 'address', label: 'Address', type: 'textarea', required: true, minLength: 2, maxLength: 300 },
      { name: 'isActive', label: 'Status', type: 'select', required: true, options: [{ label: 'Active', value: true }, { label: 'Inactive', value: false }] }
    ]
  },
  ingredients: {
    title: 'Active ingredients',
    fields: [
      { name: 'name', label: 'Ingredient / salt name', required: true, minLength: 2, maxLength: 150 },
      { name: 'standardName', label: 'Standardized name', maxLength: 150 },
      { name: 'description', label: 'Description', type: 'textarea', maxLength: 500 }
    ]
  },
  units: {
    title: 'Medicine units',
    fields: [
      { name: 'name', label: 'Unit name', required: true, minLength: 1, maxLength: 80, placeholder: 'e.g. Tablet, Strip, Box' },
      { name: 'abbreviation', label: 'Abbreviation', required: true, minLength: 1, maxLength: 20, placeholder: 'e.g. tab, strip, ml' },
      { name: 'description', label: 'Description', type: 'textarea', maxLength: 300 },
      { name: 'isActive', label: 'Status', type: 'select', required: true, options: [{ label: 'Active', value: true }, { label: 'Inactive', value: false }] }
    ]
  }
}

const emptyForm = (fields) => Object.fromEntries(fields.map((field) => [field.name, field.type === 'select' ? '' : '']))

export default function MedicineCatalogPanel({ resource }) {
  const config = catalogs[resource]
  const [items, setItems] = useState([])
  const [loading, setLoading] = useState(true)
  const [saving, setSaving] = useState(false)
  const [editingId, setEditingId] = useState(null)
  const [form, setForm] = useState(() => emptyForm(config.fields))
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const refresh = async () => {
    setItems(await api(`/medicine-catalog/${resource}`))
  }

  useEffect(() => {
    let active = true
    api(`/medicine-catalog/${resource}`)
      .then((data) => { if (active) setItems(data) })
      .catch((err) => { if (active) setError(err.message) })
      .finally(() => { if (active) setLoading(false) })
    return () => { active = false }
  }, [resource])

  const resetForm = () => {
    setEditingId(null)
    setForm(emptyForm(config.fields))
    setError('')
  }

  const edit = (item) => {
    setEditingId(item.id)
    setForm(Object.fromEntries(config.fields.map((field) => [field.name, item[field.name] ?? (field.type === 'checkbox' ? false : '')])))
    setError('')
    setNotice('')
  }

  const submit = async (event) => {
    event.preventDefault()
    setError('')
    setNotice('')
    for (const field of config.fields) {
      if (field.type === 'checkbox') continue
      const value = String(form[field.name] ?? '').trim()
      if (field.required && !value) {
        setError(`${field.label} is required.`)
        return
      }
      if (value && field.minLength && value.length < field.minLength) {
        setError(`${field.label} must be at least ${field.minLength} characters.`)
        return
      }
      if (value && field.pattern && !new RegExp(field.pattern).test(value)) {
        setError(`${field.label} is not in a valid format.`)
        return
      }
    }

    if (!event.currentTarget.reportValidity()) return

    const payload = Object.fromEntries(Object.entries(form).map(([key, value]) => [
      key,
      typeof value === 'string' ? value.trim() || null : value
    ]))
    setSaving(true)
    try {
      await api(editingId ? `/medicine-catalog/${resource}/${editingId}` : `/medicine-catalog/${resource}`, {
        method: editingId ? 'PUT' : 'POST',
        body: payload
      })
      await refresh()
      setNotice(editingId ? 'Catalog entry updated.' : 'Catalog entry added.')
      resetForm()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const remove = async (item) => {
    if (!window.confirm(`Delete ${item.name}?`)) return
    setError('')
    setNotice('')
    try {
      await api(`/medicine-catalog/${resource}/${item.id}`, { method: 'DELETE' })
      await refresh()
      setNotice('Catalog entry deleted.')
    } catch (err) {
      setError(err.message)
    }
  }

  return (
    <section className="space-y-5">
      <div>
        <h2 className="text-xl font-semibold">{config.title}</h2>
        <p className="mt-1 text-sm text-slate-600">Maintain reusable reference data for the medicine catalog.</p>
      </div>

      {error && <p role="alert" className="rounded-md bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-md bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      <form onSubmit={submit} className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
        <div className="flex items-center justify-between gap-3">
          <h3 className="font-semibold">{editingId ? 'Edit entry' : 'Add entry'}</h3>
          {editingId && <button type="button" className="text-sm text-slate-600 hover:underline" onClick={resetForm}>Cancel edit</button>}
        </div>
        <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          {config.fields.map((field) => (
            <label key={field.name} className={`block text-sm font-medium ${field.type === 'textarea' ? 'sm:col-span-2' : ''}`}>
              {field.type === 'select' ? (
                <>{field.label}{field.required && <span className="text-red-600"> *</span>}<select
                  className="input"
                  required={field.required}
                  value={form[field.name] === true ? 'true' : form[field.name] === false ? 'false' : ''}
                  onChange={(event) => setForm((current) => ({ ...current, [field.name]: event.target.value === 'true' }))}
                >
                  <option value="">Select status</option>
                  {field.options.map((option) => <option key={option.label} value={String(option.value)}>{option.label}</option>)}
                </select></>
              ) : field.type === 'textarea' ? (
                <>{field.label}{field.required && <span className="text-red-600"> *</span>}<textarea
                  className="input min-h-20"
                  required={field.required}
                  minLength={field.minLength}
                  maxLength={field.maxLength}
                  value={form[field.name]}
                  onChange={(event) => setForm((current) => ({ ...current, [field.name]: event.target.value }))}
                /></>
              ) : (
                <>{field.label}{field.required && <span className="text-red-600"> *</span>}<input
                  className="input"
                  type={field.type || 'text'}
                  required={field.required}
                  minLength={field.minLength}
                  maxLength={field.maxLength}
                  pattern={field.pattern}
                  title={field.title}
                  placeholder={field.placeholder}
                  value={form[field.name]}
                  onChange={(event) => setForm((current) => ({ ...current, [field.name]: event.target.value }))}
                /></>
              )}
            </label>
          ))}
        </div>
        <button type="submit" className="btn sm:w-auto" disabled={saving}>{saving ? 'Saving…' : editingId ? 'Save changes' : 'Add entry'}</button>
      </form>

      <div className="overflow-x-auto rounded-xl border border-slate-200 bg-white">
        {loading ? <p className="p-5 text-slate-600">Loading…</p> : items.length === 0 ? (
          <p className="p-5 text-slate-600">No entries yet.</p>
        ) : (
          <table className="w-full min-w-[560px] text-left text-sm">
            <thead className="bg-slate-50 text-slate-600">
              <tr><th className="px-4 py-3 font-medium">Name</th><th className="px-4 py-3 font-medium">Details</th><th className="px-4 py-3 font-medium">Status</th><th className="px-4 py-3 font-medium">Actions</th></tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {items.map((item) => (
                <tr key={item.id}>
                  <td className="px-4 py-3 font-medium">{item.name}</td>
                  <td className="px-4 py-3 text-slate-600">{item.abbreviation || item.contactPerson || item.email || item.standardName || item.description || item.phone || '—'}</td>
                  <td className="px-4 py-3">{item.isActive === undefined ? '—' : item.isActive ? 'Active' : 'Inactive'}</td>
                  <td className="px-4 py-3"><div className="flex gap-3">
                    <button type="button" className="font-medium text-brand hover:underline" onClick={() => edit(item)}>Edit</button>
                    <button type="button" className="font-medium text-red-700 hover:underline" onClick={() => remove(item)}>Delete</button>
                  </div></td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>
    </section>
  )
}
