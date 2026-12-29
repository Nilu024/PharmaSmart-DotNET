import { useEffect, useMemo, useState } from 'react'
import { api } from '../api/client'

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 })
const newKey = () => globalThis.crypto?.randomUUID?.() || `${Date.now()}-${Math.random().toString(16).slice(2)}`

export default function SalesBilling() {
  const [medicines, setMedicines] = useState([])
  const [customers, setCustomers] = useState([])
  const [prescriptions, setPrescriptions] = useState([])
  const [sales, setSales] = useState([])
  const [cart, setCart] = useState([])
  const [medicineId, setMedicineId] = useState('')
  const [unit, setUnit] = useState('')
  const [quantity, setQuantity] = useState('1')
  const [customerId, setCustomerId] = useState('')
  const [customerFormOpen, setCustomerFormOpen] = useState(false)
  const [customerForm, setCustomerForm] = useState({ customerName: '', phone: '', email: '', address: '' })
  const [prescriptionId, setPrescriptionId] = useState('')
  const [paymentMethod, setPaymentMethod] = useState('Cash')
  const [discountAmount, setDiscountAmount] = useState('0')
  const [idempotencyKey, setIdempotencyKey] = useState(newKey)
  const [invoice, setInvoice] = useState(null)
  const [returnInvoice, setReturnInvoice] = useState(null)
  const [error, setError] = useState('')
  const [notice, setNotice] = useState('')
  const [saving, setSaving] = useState(false)

  const refresh = async () => {
    const [medicineData, customerData, prescriptionData, salesData] = await Promise.all([
      api('/medicines'), api('/customers'), api('/prescriptions'), api('/sales')
    ])
    setMedicines(medicineData.filter((item) => item.status === 'Active'))
    setCustomers(customerData)
    setPrescriptions(prescriptionData)
    setSales(salesData)
  }

  useEffect(() => {
    let active = true
    Promise.all([api('/medicines'), api('/customers'), api('/prescriptions'), api('/sales')])
      .then(([medicineData, customerData, prescriptionData, salesData]) => {
        if (active) {
          setMedicines(medicineData.filter((item) => item.status === 'Active'))
          setCustomers(customerData)
          setPrescriptions(prescriptionData)
          setSales(salesData)
        }
      })
      .catch((err) => { if (active) setError(err.message) })
    return () => { active = false }
  }, [])

  const selectedMedicine = medicines.find((item) => String(item.id) === medicineId)
  const selectedUnit = selectedMedicine?.units.find((item) => String(item.medicineUnitId) === unit)
  const isRestricted = (item) => item.requiresPrescription || item.schedule !== 'OTC'
  const verifiedPrescriptions = prescriptions.filter((item) =>
    item.verificationStatus === 'Verified' && (!customerId || String(item.customerId) === customerId))
  const subtotal = useMemo(() => cart.reduce((sum, item) => sum + item.unit.price * item.quantity, 0), [cart])

  const addToCart = (event) => {
    event.preventDefault()
    if (!selectedMedicine || !selectedUnit || Number(quantity) <= 0) return
    setCart((current) => [...current, {
      medicine: selectedMedicine,
      medicineId: selectedMedicine.id,
      unit: selectedUnit,
      quantity: Number(quantity)
    }])
    setMedicineId('')
    setUnit('')
    setQuantity('1')
    setError('')
  }

  const checkout = async (event) => {
    event.preventDefault()
    if (!cart.length) return
    setSaving(true)
    setError('')
    setNotice('')
    try {
      const customer = customers.find((item) => String(item.id) === customerId)
      const response = await api('/sales', {
        method: 'POST',
        body: {
          idempotencyKey,
          customerId: customerId ? Number(customerId) : null,
          paymentMethod,
          transactionReference: null,
          discountAmount: Number(discountAmount),
          items: cart.map((item) => ({
            medicineId: item.medicineId,
            unit: item.unit.abbreviation || item.unit.name,
            quantity: item.quantity,
            batchId: null,
            overrideReason: null
          })),
          prescriptionId: prescriptionId ? Number(prescriptionId) : null,
          patientName: customer?.customerName || null
        }
      })
      setInvoice(response.invoice)
      setCart([])
      setDiscountAmount('0')
      setPrescriptionId('')
      setIdempotencyKey(newKey())
      setNotice(response.duplicate ? 'This checkout was already processed; showing the saved invoice.' : 'Sale completed and FEFO stock updated.')
      await refresh()
    } catch (err) {
      setError(err.message)
    } finally {
      setSaving(false)
    }
  }

  const createCustomer = async () => {
    if (!customerForm.customerName.trim()) {
      setError('Customer name is required.')
      return
    }
    setError('')
    setNotice('')
    try {
      const customer = await api('/customers', { method: 'POST', body: customerForm })
      await refresh()
      setCustomerId(String(customer.id))
      setCustomerForm({ customerName: '', phone: '', email: '', address: '' })
      setCustomerFormOpen(false)
      setNotice('Customer added to the register.')
    } catch (err) {
      setError(err.message)
    }
  }

  const viewInvoice = async (id) => {
    setError('')
    try {
      const result = await api(`/sales/${id}`)
      setInvoice(result)
    } catch (err) {
      setError(err.message)
    }
  }

  const processReturn = async (event) => {
    event.preventDefault()
    if (!returnInvoice) return
    const values = new FormData(event.currentTarget)
    const returnItems = returnInvoice.items.map((item) => {
      const quantity = Number(values.get(`qty-${item.id}`) || 0)
      const condition = values.get(`condition-${item.id}`) || 'Damaged'
      return {
        saleItemId: item.id,
        quantity,
        condition,
        restockQuantity: condition === 'Sealed' ? quantity * item.conversionFactor : 0
      }
    }).filter((item) => item.quantity > 0)
    if (!returnItems.length) {
      setError('Enter a return quantity for at least one invoice line.')
      return
    }
    setSaving(true)
    setError('')
    setNotice('')
    try {
      const result = await api(`/sales/${returnInvoice.id}/returns`, {
        method: 'POST',
        body: { reason: values.get('reason'), items: returnItems }
      })
      setNotice(`Return ${result.returnNumber} recorded. Refund: ${money.format(result.totalRefund)}.`)
      setReturnInvoice(null)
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
        <p className="text-sm font-medium uppercase tracking-wide text-brand">Point of sale</p>
        <h1 className="mt-1 text-3xl font-semibold">Sales & billing</h1>
        <p className="mt-1 text-slate-600">Add items, collect payment and allocate unexpired stock by FEFO.</p>
      </header>
      {error && <p role="alert" className="rounded-lg bg-red-50 p-3 text-sm text-red-700">{error}</p>}
      {notice && <p role="status" className="rounded-lg bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

      <div className="grid gap-5 xl:grid-cols-[1.2fr_1fr]">
        <section className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-lg font-semibold">Add to bill</h2>
          <form onSubmit={addToCart} className="grid gap-3 sm:grid-cols-2">
            <label className="text-sm font-medium sm:col-span-2">Medicine
              <select className="input" required value={medicineId} onChange={(event) => { setMedicineId(event.target.value); setUnit('') }}>
                <option value="">Search/select medicine</option>
                {medicines.map((item) => <option key={item.id} value={item.id}>{item.name} · {item.strength} · {item.schedule}</option>)}
              </select>
            </label>
            <label className="text-sm font-medium">Selling unit
              <select className="input" required value={unit} onChange={(event) => setUnit(event.target.value)}>
                <option value="">Select unit</option>
                {(selectedMedicine?.units || []).filter((item) => item.isSellable).map((item) => <option key={item.medicineUnitId} value={item.medicineUnitId}>{item.name} · {money.format(item.price)}</option>)}
              </select>
            </label>
            <label className="text-sm font-medium">Quantity
              <input className="input" required type="number" step="0.001" min="0.001" value={quantity} onChange={(event) => setQuantity(event.target.value)} />
            </label>
            <button className="btn sm:col-span-2 sm:w-auto">Add item</button>
          </form>

          {cart.length > 0 && (
            <div className="overflow-x-auto">
              <table className="w-full min-w-[440px] text-left text-sm">
                <thead className="text-slate-500"><tr>{['Medicine', 'Qty / unit', 'Price', 'Amount', ''].map((head) => <th key={head} className="px-2 py-2 font-medium">{head}</th>)}</tr></thead>
                <tbody className="divide-y divide-slate-100">{cart.map((item, index) => <tr key={`${item.medicineId}-${index}`}><td className="px-2 py-3">{item.medicine.name}</td><td className="px-2 py-3">{item.quantity} · {item.unit.abbreviation || item.unit.name}</td><td className="px-2 py-3">{money.format(item.unit.price)}</td><td className="px-2 py-3">{money.format(item.unit.price * item.quantity)}</td><td className="px-2 py-3"><button type="button" className="text-red-700 hover:underline" onClick={() => setCart((current) => current.filter((_, idx) => idx !== index))}>Remove</button></td></tr>)}</tbody>
              </table>
            </div>
          )}
        </section>

        <form onSubmit={checkout} className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
          <h2 className="text-lg font-semibold">Checkout</h2>
          <label className="block text-sm font-medium">Customer
            <select className="input" value={customerId} onChange={(event) => { setCustomerId(event.target.value); setPrescriptionId('') }}>
              <option value="">Walk-in customer</option>
              {customers.map((item) => <option key={item.id} value={item.id}>{item.customerName}{item.phone ? ` · ${item.phone}` : ''}</option>)}
            </select>
          </label>
          <button type="button" className="text-left text-sm font-medium text-brand hover:underline" onClick={() => setCustomerFormOpen((open) => !open)}>{customerFormOpen ? 'Cancel adding customer' : '+ Add customer'}</button>
          {customerFormOpen && <div className="grid gap-3 rounded-lg bg-slate-50 p-3 sm:grid-cols-2">
            {[
              ['customerName', 'Customer name', 'text'],
              ['phone', 'Phone', 'tel'],
              ['email', 'Email', 'email'],
              ['address', 'Address', 'text']
            ].map(([name, label, type]) => <label key={name} className="text-sm font-medium">{label}<input className="input mt-0" type={type} required={name === 'customerName'} value={customerForm[name]} onChange={(event) => setCustomerForm((current) => ({ ...current, [name]: event.target.value }))} /></label>)}
            <button type="button" className="rounded-md bg-brand px-3 py-2 text-sm font-medium text-white sm:col-span-2" onClick={createCustomer}>Save customer</button>
          </div>}
          <label className="block text-sm font-medium">Verified prescription
            <select className="input" value={prescriptionId} onChange={(event) => setPrescriptionId(event.target.value)}>
              <option value="">Not required / select one</option>
              {verifiedPrescriptions.map((item) => <option key={item.id} value={item.id}>{item.prescriptionNumber} · Dr. {item.doctorName}</option>)}
            </select>
          </label>
          {cart.some((item) => isRestricted(item.medicine)) && <p className="rounded-md bg-amber-50 p-3 text-sm text-amber-900">A verified prescription is required for this basket. Dispensing records are saved for restricted medicines.</p>}
          <label className="block text-sm font-medium">Payment method
            <select className="input" value={paymentMethod} onChange={(event) => setPaymentMethod(event.target.value)}><option>Cash</option><option>UPI</option><option>Card</option><option>Other</option></select>
          </label>
          <label className="block text-sm font-medium">Discount amount
            <input className="input" type="number" min="0" step="0.01" value={discountAmount} onChange={(event) => setDiscountAmount(event.target.value)} />
          </label>
          <div className="flex justify-between border-t border-slate-200 pt-4 text-lg font-semibold"><span>Subtotal (before tax)</span><span>{money.format(subtotal)}</span></div>
          <button className="btn" disabled={saving || !cart.length}>{saving ? 'Processing…' : `Complete sale · ${money.format(subtotal - Number(discountAmount || 0))} + tax`}</button>
          <p className="text-xs text-slate-500">A request key prevents duplicate invoices if checkout is retried.</p>
        </form>
      </div>

      {invoice && <section className="print-invoice rounded-xl border border-slate-200 bg-white p-5">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div><p className="text-sm text-slate-500">PharmaSmart · Tax invoice</p><h2 className="text-xl font-semibold">{invoice.invoiceNumber}</h2><p className="text-sm text-slate-500">{invoice.customer} · {new Date(invoice.saleDate).toLocaleString()}</p>{invoice.cashier && <p className="text-sm text-slate-500">Cashier: {invoice.cashier}</p>}</div>
          <button type="button" className="no-print rounded-md border border-slate-300 px-4 py-2 font-medium hover:border-brand" onClick={() => window.print()}>Print / Save PDF</button>
        </div>
        <div className="mt-4 overflow-x-auto"><table className="w-full min-w-[600px] text-left text-sm"><thead className="border-y border-slate-200 bg-slate-50"><tr>{['Medicine', 'Qty', 'Unit price', 'Tax', 'Line total'].map((head) => <th key={head} className="px-3 py-2">{head}</th>)}</tr></thead><tbody className="divide-y divide-slate-100">{invoice.items.map((item) => <tr key={item.id}><td className="px-3 py-2">{item.medicineName}</td><td className="px-3 py-2">{item.quantity} {item.unitSold}</td><td className="px-3 py-2">{money.format(item.unitPrice)}</td><td className="px-3 py-2">{item.taxRate}%</td><td className="px-3 py-2">{money.format(item.totalAmount)}</td></tr>)}</tbody></table></div>
        <div className="mt-4 flex flex-wrap gap-5 text-sm"><span>Subtotal: {money.format(invoice.subtotal)}</span><span>Discount: {money.format(invoice.discountAmount)}</span><span>Tax: {money.format(invoice.taxAmount)}</span><strong>Total: {money.format(invoice.grandTotal)}</strong></div>
      </section>}

      <section className="overflow-x-auto rounded-xl border border-slate-200 bg-white p-5">
        <h2 className="text-lg font-semibold">Recent invoices</h2>
        <table className="mt-3 w-full min-w-[720px] text-left text-sm">
          <thead className="bg-slate-50 text-slate-600"><tr>{['Invoice', 'Date', 'Customer', 'Total', 'Status', 'Actions'].map((head) => <th key={head} className="px-3 py-2 font-medium">{head}</th>)}</tr></thead>
          <tbody className="divide-y divide-slate-100">{sales.slice(0, 20).map((sale) => <tr key={sale.id}><td className="px-3 py-3 font-medium">{sale.invoiceNumber}</td><td className="px-3 py-3">{new Date(sale.saleDate).toLocaleString()}</td><td className="px-3 py-3">{sale.customerName}</td><td className="px-3 py-3">{money.format(sale.grandTotal)}</td><td className="px-3 py-3">{sale.saleStatus}</td><td className="px-3 py-3"><div className="flex gap-3"><button type="button" className="text-brand hover:underline" onClick={() => viewInvoice(sale.id)}>Invoice</button>{sale.saleStatus === 'Completed' && <button type="button" className="text-brand hover:underline" onClick={async () => { try { setReturnInvoice(await api(`/sales/${sale.id}`)) } catch (err) { setError(err.message) } }}>Return</button>}</div></td></tr>)}</tbody>
        </table>
      </section>

      {returnInvoice && <form onSubmit={processReturn} className="space-y-4 rounded-xl border border-slate-200 bg-white p-5">
        <div><h2 className="text-lg font-semibold">Return invoice {returnInvoice.invoiceNumber}</h2><p className="text-sm text-slate-500">Only sealed, unexpired product can be put back into available stock.</p></div>
        {returnInvoice.items.map((item) => <div key={item.id} className="grid gap-2 rounded-lg bg-slate-50 p-3 sm:grid-cols-3">
          <p className="self-center text-sm font-medium">{item.medicineName} · {item.quantity} {item.unitSold} sold</p>
          <label className="text-sm">Return quantity<input className="input mt-0" name={`qty-${item.id}`} type="number" step="0.001" min="0" max={item.quantity} /></label>
          <label className="text-sm">Condition<select className="input mt-0" name={`condition-${item.id}`}><option>Damaged</option><option>Sealed</option><option>Other</option></select></label>
        </div>)}
        <label className="block text-sm font-medium">Reason<input className="input" required name="reason" maxLength="500" /></label>
        <div className="flex gap-3"><button className="btn w-auto" disabled={saving}>{saving ? 'Saving…' : 'Record return'}</button><button type="button" className="rounded-md border border-slate-300 px-4 py-2" onClick={() => setReturnInvoice(null)}>Cancel</button></div>
      </form>}
    </div>
  )
}
