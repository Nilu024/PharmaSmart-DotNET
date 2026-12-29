import { useEffect, useState } from 'react'
import { api } from '../api/client'

const emptySupplier = { supplierName: '', contactPerson: '', phone: '', email: '', gstNumber: '', address: '' }

export default function Purchasing({ mode = 'purchases' }) {
  const [suppliers, setSuppliers] = useState([])
  const [medicines, setMedicines] = useState([])
  const [orders, setOrders] = useState([])
  const [purchaseReturns, setPurchaseReturns] = useState([])
  const [batches, setBatches] = useState([])
  const [returnForm, setReturnForm] = useState({ supplierId: '', purchaseOrderId: '', batchId: '', quantity: '', unitPrice: '', reason: '' })
  const [supplierForm, setSupplierForm] = useState(emptySupplier)
  const [purchaseForm, setPurchaseForm] = useState({ supplierId: '', medicineId: '', quantity: '', unitPurchasePrice: '', expectedMrp: '', taxRate: '0', expectedDeliveryDate: '' })
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [saving, setSaving] = useState(false)

  const refresh = async () => {
    const [supplierData, medicineData, orderData, returnData, batchData] = await Promise.all([
      api('/suppliers'), api('/medicines'), api('/purchases'), api('/purchase-returns'), api('/inventory/batches?includeExpired=true')
    ])
    setSuppliers(supplierData)
    setMedicines(medicineData.filter((medicine) => medicine.status === 'Active'))
    setOrders(orderData)
    setPurchaseReturns(returnData)
    setBatches(batchData)
  }

  useEffect(() => {
    let active = true
    Promise.all([api('/suppliers'), api('/medicines'), api('/purchases'), api('/purchase-returns'), api('/inventory/batches?includeExpired=true')])
      .then(([supplierData, medicineData, orderData, returnData, batchData]) => {
        if (active) {
          setSuppliers(supplierData)
          setMedicines(medicineData.filter((medicine) => medicine.status === 'Active'))
          setOrders(orderData)
          setPurchaseReturns(returnData)
          setBatches(batchData)
        }
      })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [])

  const saveSupplier = async (event) => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      await api('/suppliers', { method: 'POST', body: supplierForm })
      setSupplierForm(emptySupplier)
      setNotice('Supplier added.')
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const createOrder = async (event) => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      const { medicineId, supplierId, quantity, unitPurchasePrice, expectedMrp, taxRate, expectedDeliveryDate } = purchaseForm
      await api('/purchases', {
        method: 'POST',
        body: {
          supplierId: Number(supplierId),
          expectedDeliveryDate: expectedDeliveryDate || null,
          items: [{ medicineId: Number(medicineId), quantity: Number(quantity), unitPurchasePrice: Number(unitPurchasePrice), expectedMrp: Number(expectedMrp), taxRate: Number(taxRate) }]
        }
      })
      setNotice('Purchase order created. Receive the delivery to add batches to stock.')
      setPurchaseForm({ ...purchaseForm, quantity: '', unitPurchasePrice: '', expectedMrp: '' })
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const receiveOrder = async (order, event) => {
    event.preventDefault()
    const values = new FormData(event.currentTarget)
    const line = order.items[0]
    setSaving(true)
    setError('')
    setNotice('')
    try {
      await api(`/purchases/${order.id}/receive`, {
        method: 'POST',
        body: {
          supplierInvoiceNumber: values.get('supplierInvoiceNumber') || null,
          items: [{
            purchaseOrderItemId: line.id,
            batchNumber: values.get('batchNumber'),
            manufacturingDate: values.get('manufacturingDate') || null,
            expiryDate: values.get('expiryDate'),
            receivedQuantity: Number(values.get('receivedQuantity')),
            acceptedQuantity: Number(values.get('acceptedQuantity')),
            purchasePrice: Number(values.get('purchasePrice')),
            mrp: Number(values.get('mrp'))
          }]
        }
      })
      setNotice(`Goods received for ${order.orderNumber}.`)
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const deactivateSupplier = async (supplier) => {
    if (!window.confirm(`Deactivate ${supplier.supplierName}?`)) return
    try {
      await api(`/suppliers/${supplier.id}`, { method: 'DELETE' })
      setNotice('Supplier deactivated.')
      await refresh()
    } catch (err) {
      setError(err.message)
    }
  }

  const createPurchaseReturn = async (event) => {
    event.preventDefault()
    setSaving(true)
    setError('')
    setNotice('')
    try {
      await api('/purchase-returns', {
        method: 'POST',
        body: {
          supplierId: Number(returnForm.supplierId),
          purchaseOrderId: returnForm.purchaseOrderId ? Number(returnForm.purchaseOrderId) : null,
          reason: returnForm.reason,
          items: [{ batchId: Number(returnForm.batchId), quantity: Number(returnForm.quantity), unitPrice: Number(returnForm.unitPrice) }]
        }
      })
      setNotice('Supplier return recorded and stock reduced.')
      setReturnForm({ ...returnForm, quantity: '', reason: '' })
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const inputSupplier = (name, label, type = 'text') => (
    <label key={name} className="text-sm font-medium">{label}
      <input className="input" type={type} required={['supplierName', 'phone', 'email', 'contactPerson', 'address'].includes(name)} value={supplierForm[name]} onChange={(event) => setSupplierForm((current) => ({ ...current, [name]: event.target.value }))} />
    </label>
  )

  return (
    <div className="space-y-6">
      <header>
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Supply chain</p>
        <h1 className="mt-1 text-3xl font-semibold">{mode === 'suppliers' ? 'Supplier management' : 'Purchasing & receiving'}</h1>
        <p className="mt-1 text-slate-600">Create purchase orders, record supplier receipts and register batch stock.</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      {mode === 'suppliers' ? (
        <div className="grid gap-5 xl:grid-cols-[1fr_1.2fr]">
          <form onSubmit={saveSupplier} className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2">
            <h2 className="text-lg font-semibold sm:col-span-2">Add supplier</h2>
            {inputSupplier('supplierName', 'Supplier name')}
            {inputSupplier('contactPerson', 'Contact person')}
            {inputSupplier('phone', 'Phone', 'tel')}
            {inputSupplier('email', 'Email', 'email')}
            {inputSupplier('gstNumber', 'GST number')}
            {inputSupplier('address', 'Address')}
            <button className="btn sm:col-span-2" disabled={saving}>{saving ? 'Saving…' : 'Add supplier'}</button>
          </form>
          <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
            <h2 className="text-lg font-semibold">Supplier directory</h2>
            <table className="mt-3 w-full min-w-[620px] text-left text-sm">
              <thead className="bg-slate-50 text-slate-600"><tr>{['Supplier', 'Contact', 'Phone', 'GST', 'Status', ''].map((head) => <th key={head} className="px-3 py-2 font-medium">{head}</th>)}</tr></thead>
              <tbody className="divide-y divide-slate-100">{suppliers.map((supplier) => <tr key={supplier.id}><td className="px-3 py-3 font-medium">{supplier.supplierName}</td><td className="px-3 py-3">{supplier.contactPerson || '—'}</td><td className="px-3 py-3">{supplier.phone || '—'}</td><td className="px-3 py-3">{supplier.gstNumber || '—'}</td><td className="px-3 py-3">{supplier.status}</td><td className="px-3 py-3">{supplier.status === 'Active' && <button type="button" className="text-red-700 hover:underline" onClick={() => deactivateSupplier(supplier)}>Deactivate</button>}</td></tr>)}</tbody>
            </table>
          </section>
        </div>
      ) : (
        <>
          <form onSubmit={createOrder} className="grid gap-4 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2 xl:grid-cols-4">
            <h2 className="text-lg font-semibold sm:col-span-2 xl:col-span-4">Create purchase order</h2>
            <label className="text-sm font-medium">Supplier<select className="input" required value={purchaseForm.supplierId} onChange={(event) => setPurchaseForm((current) => ({ ...current, supplierId: event.target.value }))}><option value="">Select supplier</option>{suppliers.filter((supplier) => supplier.status === 'Active').map((supplier) => <option key={supplier.id} value={supplier.id}>{supplier.supplierName}</option>)}</select></label>
            <label className="text-sm font-medium">Medicine<select className="input" required value={purchaseForm.medicineId} onChange={(event) => setPurchaseForm((current) => ({ ...current, medicineId: event.target.value }))}><option value="">Select medicine</option>{medicines.map((medicine) => <option key={medicine.id} value={medicine.id}>{medicine.name} · {medicine.strength}</option>)}</select></label>
            <label className="text-sm font-medium">Quantity<input className="input" type="number" step="0.001" min="0.001" required value={purchaseForm.quantity} onChange={(event) => setPurchaseForm((current) => ({ ...current, quantity: event.target.value }))} /></label>
            <label className="text-sm font-medium">Purchase price / unit<input className="input" type="number" step="0.01" min="0" required value={purchaseForm.unitPurchasePrice} onChange={(event) => setPurchaseForm((current) => ({ ...current, unitPurchasePrice: event.target.value }))} /></label>
            <label className="text-sm font-medium">Expected MRP<input className="input" type="number" step="0.01" min="0.01" required value={purchaseForm.expectedMrp} onChange={(event) => setPurchaseForm((current) => ({ ...current, expectedMrp: event.target.value }))} /></label>
            <label className="text-sm font-medium">Tax rate (%)<input className="input" type="number" step="0.01" min="0" max="100" required value={purchaseForm.taxRate} onChange={(event) => setPurchaseForm((current) => ({ ...current, taxRate: event.target.value }))} /></label>
            <label className="text-sm font-medium">Expected delivery<input className="input" type="date" value={purchaseForm.expectedDeliveryDate} onChange={(event) => setPurchaseForm((current) => ({ ...current, expectedDeliveryDate: event.target.value }))} /></label>
            <button className="btn sm:col-span-2 xl:col-span-4 xl:w-auto" disabled={saving}>{saving ? 'Saving…' : 'Create order'}</button>
          </form>

          <section className="space-y-4">
            <h2 className="text-xl font-semibold">Purchase orders</h2>
            {orders.map((order) => (
              <article key={order.id} className="rounded-xl border border-slate-200 bg-white p-5">
                <div className="flex flex-wrap items-start justify-between gap-3">
                  <div><h3 className="font-semibold">{order.orderNumber}</h3><p className="text-sm text-slate-500">{order.supplierName} · {order.orderDate} · {order.status}</p></div>
                  <p className="font-semibold">₹{Number(order.totalAmount).toFixed(2)}</p>
                </div>
                <div className="mt-3 text-sm">{order.items.map((item) => <p key={item.id}>{item.medicineName} · {item.orderedQuantity} units · ₹{Number(item.unitPurchasePrice).toFixed(2)} / unit</p>)}</div>
                {order.status !== 'Received' && order.items.length > 0 && (
                  <details className="mt-4">
                    <summary className="cursor-pointer font-medium text-brand">Record goods receipt</summary>
                    <form onSubmit={(event) => receiveOrder(order, event)} className="mt-3 grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
                      <label className="text-sm font-medium">Supplier invoice<input className="input" name="supplierInvoiceNumber" maxLength="100" /></label>
                      <label className="text-sm font-medium">Batch number<input className="input" name="batchNumber" required maxLength="100" /></label>
                      <label className="text-sm font-medium">Manufacturing date<input className="input" name="manufacturingDate" type="date" /></label>
                      <label className="text-sm font-medium">Expiry date<input className="input" name="expiryDate" type="date" required /></label>
                      <label className="text-sm font-medium">Received quantity<input className="input" name="receivedQuantity" type="number" step="0.001" min="0.001" defaultValue={order.items[0].orderedQuantity} required /></label>
                      <label className="text-sm font-medium">Accepted quantity<input className="input" name="acceptedQuantity" type="number" step="0.001" min="0" defaultValue={order.items[0].orderedQuantity} required /></label>
                      <label className="text-sm font-medium">Purchase price<input className="input" name="purchasePrice" type="number" step="0.01" min="0" defaultValue={order.items[0].unitPurchasePrice} required /></label>
                      <label className="text-sm font-medium">MRP<input className="input" name="mrp" type="number" step="0.01" min="0.01" defaultValue={order.items[0].expectedMrp} required /></label>
                      <button className="btn sm:col-span-2 xl:col-span-4 xl:w-auto" disabled={saving}>{saving ? 'Saving…' : 'Receive and add to stock'}</button>
                    </form>
                  </details>
                )}
              </article>
            ))}
            {!orders.length && <p className="rounded-xl border border-slate-200 bg-white p-6 text-slate-500">No purchase orders recorded yet.</p>}
          </section>

          <form onSubmit={createPurchaseReturn} className="grid gap-3 rounded-xl border border-slate-200 bg-white p-5 sm:grid-cols-2 xl:grid-cols-3">
            <h2 className="text-lg font-semibold sm:col-span-2 xl:col-span-3">Return stock to supplier</h2>
            <label className="text-sm font-medium">Supplier<select className="input" required value={returnForm.supplierId} onChange={(event) => setReturnForm((current) => ({ ...current, supplierId: event.target.value, purchaseOrderId: '' }))}><option value="">Select supplier</option>{suppliers.map((supplier) => <option key={supplier.id} value={supplier.id}>{supplier.supplierName}</option>)}</select></label>
            <label className="text-sm font-medium">Related purchase order (optional)<select className="input" value={returnForm.purchaseOrderId} onChange={(event) => setReturnForm((current) => ({ ...current, purchaseOrderId: event.target.value }))}><option value="">Not specified</option>{orders.filter((order) => String(order.supplierId) === returnForm.supplierId).map((order) => <option key={order.id} value={order.id}>{order.orderNumber}</option>)}</select></label>
            <label className="text-sm font-medium">Batch<select className="input" required value={returnForm.batchId} onChange={(event) => {
              const batch = batches.find((item) => String(item.id) === event.target.value)
              setReturnForm((current) => ({ ...current, batchId: event.target.value, unitPrice: String(batch?.purchasePrice ?? '') }))
            }}><option value="">Select batch</option>{batches.map((batch) => <option key={batch.id} value={batch.id}>{batch.medicineName} · {batch.batchNumber} · {batch.quantityOnHand}</option>)}</select></label>
            <label className="text-sm font-medium">Quantity<input className="input" required type="number" step="0.001" min="0.001" value={returnForm.quantity} onChange={(event) => setReturnForm((current) => ({ ...current, quantity: event.target.value }))} /></label>
            <label className="text-sm font-medium">Return price / unit<input className="input" required type="number" step="0.01" min="0" value={returnForm.unitPrice} onChange={(event) => setReturnForm((current) => ({ ...current, unitPrice: event.target.value }))} /></label>
            <label className="text-sm font-medium">Reason<input className="input" required maxLength="500" value={returnForm.reason} onChange={(event) => setReturnForm((current) => ({ ...current, reason: event.target.value }))} /></label>
            <button className="btn sm:col-span-2 xl:col-span-3 xl:w-auto" disabled={saving}>{saving ? 'Saving…' : 'Record supplier return'}</button>
            <div className="sm:col-span-2 xl:col-span-3"><h3 className="font-semibold">Recent supplier returns</h3>{purchaseReturns.slice(0, 10).map((item) => <p key={item.id} className="border-t border-slate-100 py-2 text-sm">{item.returnNumber} · {item.supplierName} · ₹{Number(item.totalAmount).toFixed(2)} · {item.status}</p>)}</div>
          </form>
        </>
      )}
    </div>
  )
}
