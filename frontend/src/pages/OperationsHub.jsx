import { useEffect, useState } from 'react'
import { api } from '../api/client'

export default function OperationsHub({ mode }) {
  const [items, setItems] = useState([])
  const [roles, setRoles] = useState([])
  const [settings, setSettings] = useState([])
  const [form, setForm] = useState({ key: '', value: '', description: '' })
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')

  const refresh = async () => {
    if (mode === 'notifications') setItems(await api('/notifications'))
    else if (mode === 'compliance') setItems(await api('/compliance/restricted-drugs'))
    else if (mode === 'admin') {
      const [users, userRoles, savedSettings, audit] = await Promise.all([
        api('/users'), api('/users/roles'), api('/settings'), api('/audit-logs')
      ])
      setItems(users)
      setRoles(userRoles)
      setSettings(savedSettings)
      setAuditLogs(audit)
    }
  }

  const [auditLogs, setAuditLogs] = useState([])

  useEffect(() => {
    let active = true
    const calls = mode === 'notifications' ? [api('/notifications')]
      : mode === 'compliance' ? [api('/compliance/restricted-drugs')]
        : [api('/users'), api('/users/roles'), api('/settings'), api('/audit-logs')]
    Promise.all(calls)
      .then((result) => {
        if (!active) return
        if (mode === 'notifications' || mode === 'compliance') setItems(result[0])
        else {
          setItems(result[0])
          setRoles(result[1])
          setSettings(result[2])
          setAuditLogs(result[3])
        }
      })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [mode])

  const markRead = async (item) => {
    try {
      await api(`/notifications/${item.id}/read`, { method: 'PUT' })
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const updateUser = async (item, event) => {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    setError('')
    setNotice('')
    try {
      await api(`/users/${item.id}`, {
        method: 'PUT',
        body: {
          fullName: values.get('fullName'),
          phone: values.get('phone') || null,
          role: values.get('role'),
          status: values.get('status')
        }
      })
      setNotice(`Updated access for ${item.email}.`)
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const saveSetting = async (event) => {
    event.preventDefault()
    setError('')
    setNotice('')
    try {
      await api(`/settings/${encodeURIComponent(form.key)}`, {
        method: 'PUT',
        body: { settingValue: form.value, description: form.description || null }
      })
      setForm({ key: '', value: '', description: '' })
      setNotice('Setting saved.')
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const title = mode === 'notifications' ? 'Notifications'
    : mode === 'compliance' ? 'Restricted-drug register'
      : 'Administration'

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">{mode === 'compliance' ? 'Dispensing records' : 'System operations'}</p>
        <h1 className="mt-1 text-3xl font-semibold">{title}</h1>
        <p className="mt-1 text-slate-600">{mode === 'compliance' ? 'Restricted dispensing records include prescription, batch and prescriber references.' : mode === 'notifications' ? 'Expiry, low-stock and operational alerts for your account.' : 'Manage user roles, pharmacy settings and append-only activity records.'}</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      {mode === 'notifications' && <section className="space-y-3">
        {items.map((item) => <article key={item.id} className={`flex flex-wrap items-start justify-between gap-4 rounded-xl border p-5 ${item.isRead ? 'border-slate-200 bg-white' : 'border-amber-200 bg-amber-50/60'}`}>
          <div><div className="flex items-center gap-2"><h2 className="font-semibold">{item.title}</h2><span className="rounded-full bg-white px-2 py-1 text-xs text-slate-600">{item.notificationType}</span></div><p className="mt-1 text-sm text-slate-600">{item.message}</p><p className="mt-2 text-xs text-slate-500">{new Date(item.createdAt).toLocaleString()}</p></div>
          {!item.isRead && <button type="button" className="text-sm font-medium text-brand hover:underline" onClick={() => markRead(item)}>Mark read</button>}
        </article>)}
        {!items.length && <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-500">No notifications.</p>}
      </section>}

      {mode === 'compliance' && <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
        <p className="mb-4 rounded-lg bg-amber-50 p-3 text-sm text-amber-900">This application records dispensing data. Confirm required fields, retention and reporting rules with your local regulator before production use.</p>
        <table className="w-full min-w-[1000px] text-left text-sm">
          <thead className="bg-slate-50 text-slate-600"><tr>{['Dispensed', 'Medicine / batch', 'Patient', 'Prescriber', 'Registration', 'Base quantity', 'Prescription', 'Sale'].map((head) => <th key={head} className="px-3 py-3 font-medium">{head}</th>)}</tr></thead>
          <tbody className="divide-y divide-slate-100">{items.map((item) => <tr key={item.id}><td className="px-3 py-3">{new Date(item.dispensedAt).toLocaleString()}</td><td className="px-3 py-3">{item.medicineName}<span className="block text-xs text-slate-500">Batch {item.batchId}</span></td><td className="px-3 py-3">{item.patientName}</td><td className="px-3 py-3">{item.prescriberName}</td><td className="px-3 py-3">{item.prescriberRegistrationNo || '—'}</td><td className="px-3 py-3">{item.quantityDispensed}</td><td className="px-3 py-3">{item.prescriptionId}</td><td className="px-3 py-3">{item.saleId}</td></tr>)}</tbody>
        </table>
        {!items.length && <p className="py-6 text-center text-slate-500">No restricted medicines dispensed in the selected records.</p>}
      </section>}

      {mode === 'admin' && <>
        <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-lg font-semibold">User access</h2>
          <p className="mt-1 text-sm text-slate-500">Registration assigns Cashier access. Only administrators can change roles or deactivate accounts.</p>
          <table className="mt-4 w-full min-w-[850px] text-left text-sm">
            <thead className="bg-slate-50 text-slate-600"><tr>{['Name', 'Email', 'Phone', 'Role', 'Status', ''].map((head) => <th key={head} className="px-3 py-2 font-medium">{head}</th>)}</tr></thead>
            <tbody className="divide-y divide-slate-100">{items.map((item) => <tr key={item.id}>
              <td className="px-3 py-3" colSpan="6"><form onSubmit={(event) => updateUser(item, event)} className="grid gap-2 sm:grid-cols-5">
                <input className="rounded-md border border-slate-300 px-2 py-2" name="fullName" defaultValue={item.fullName} required maxLength="100" />
                <span className="self-center text-slate-600">{item.email}</span>
                <input className="rounded-md border border-slate-300 px-2 py-2" name="phone" defaultValue={item.phone || ''} placeholder="Phone" maxLength="20" />
                <select className="rounded-md border border-slate-300 px-2 py-2" name="role" defaultValue={item.role}>{roles.map((role) => <option key={role.id} value={role.roleName}>{role.roleName}</option>)}</select>
                <div className="flex gap-2"><select className="min-w-24 rounded-md border border-slate-300 px-2 py-2" name="status" defaultValue={item.status}><option>Active</option><option>Inactive</option></select><button className="rounded-md bg-brand px-3 py-2 text-white">Save</button></div>
              </form></td>
            </tr>)}</tbody>
          </table>
        </section>

        <form onSubmit={saveSetting} className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-3">
          <h2 className="text-lg font-semibold sm:col-span-3">Application settings</h2>
          <label className="text-sm font-medium">Setting key<input className="input" required maxLength="100" value={form.key} onChange={(event) => setForm((current) => ({ ...current, key: event.target.value }))} /></label>
          <label className="text-sm font-medium">Value<input className="input" required maxLength="4000" value={form.value} onChange={(event) => setForm((current) => ({ ...current, value: event.target.value }))} /></label>
          <label className="text-sm font-medium">Description<input className="input" maxLength="255" value={form.description} onChange={(event) => setForm((current) => ({ ...current, description: event.target.value }))} /></label>
          <button className="btn sm:col-span-3 sm:w-auto">Save setting</button>
          <div className="sm:col-span-3"><h3 className="font-semibold">Saved settings</h3><div className="mt-2 divide-y divide-slate-100">{settings.map((setting) => <div key={setting.id} className="flex flex-wrap justify-between gap-2 py-2 text-sm"><span className="font-medium">{setting.settingKey} <span className="font-normal text-slate-500">· {setting.description || '—'}</span></span><span>{setting.settingValue}</span></div>)}</div></div>
        </form>

        <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-lg font-semibold">Audit log · latest 500 records</h2>
          <table className="mt-3 w-full min-w-[900px] text-left text-sm">
            <thead className="bg-slate-50 text-slate-600"><tr>{['When', 'User', 'Action', 'Entity', 'Record', 'Details'].map((head) => <th key={head} className="px-3 py-2 font-medium">{head}</th>)}</tr></thead>
            <tbody className="divide-y divide-slate-100">{auditLogs.map((log) => <tr key={log.id}><td className="px-3 py-3">{new Date(log.createdAt).toLocaleString()}</td><td className="px-3 py-3">{log.userId || 'System'}</td><td className="px-3 py-3">{log.action}</td><td className="px-3 py-3">{log.entityName}</td><td className="px-3 py-3">{log.entityId || '—'}</td><td className="max-w-72 truncate px-3 py-3" title={log.newValues || ''}>{log.newValues || '—'}</td></tr>)}</tbody>
          </table>
          {!auditLogs.length && <p className="py-5 text-slate-500">No audited operations yet.</p>}
        </section>
      </>}
    </div>
  )
}
