import { useEffect, useMemo, useState } from 'react';
import { Activity, Boxes, ClipboardList, Plus, RefreshCw, Truck, X } from 'lucide-react';

const API = import.meta.env.VITE_API_URL || 'http://localhost:5080';
const money = n => new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 2 }).format(Number(n || 0));
const blankLine = () => ({ medicineName: '', medicineCode: '', unit: 'Strip', quantity: 1, unitPrice: 0, taxPercent: 5 });

export default function App() {
  const [tab, setTab] = useState('purchases');
  const [suppliers, setSuppliers] = useState([]);
  const [purchases, setPurchases] = useState([]);
  const [batches, setBatches] = useState([]);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [showPurchase, setShowPurchase] = useState(false);
  const [showSupplier, setShowSupplier] = useState(false);
  const [receiving, setReceiving] = useState(null);
  const [supplierForm, setSupplierForm] = useState({ name:'', contactPerson:'', phone:'', email:'', address:'', gstNumber:'' });
  const [purchaseForm, setPurchaseForm] = useState({ supplierId:'', expectedDate:'', invoiceNumber:'', notes:'', items:[blankLine()] });

  async function request(path, options = {}) {
    const res = await fetch(`${API}${path}`, { headers: { 'Content-Type':'application/json', ...(options.headers || {}) }, ...options });
    if (!res.ok) { const msg = await res.text(); throw new Error(msg || `Request failed (${res.status})`); }
    return res.status === 204 ? null : res.json();
  }
  async function refresh() {
    setLoading(true); setError('');
    try {
      const [s,p,b] = await Promise.all([request('/api/suppliers'), request('/api/purchases'), request('/api/stockbatches')]);
      setSuppliers(s); setPurchases(p); setBatches(b);
    } catch (e) { setError(e.message); }
    finally { setLoading(false); }
  }
  useEffect(() => { refresh(); }, []);
  const totals = useMemo(() => ({
    value: purchases.reduce((a,p) => a + Number(p.grandTotal || 0), 0),
    pending: purchases.filter(p => p.status !== 'Received' && p.status !== 'Cancelled').length,
    stock: batches.reduce((a,b) => a + Number(b.availableQuantity || 0), 0)
  }), [purchases,batches]);

  async function saveSupplier(e) {
    e.preventDefault();
    try { await request('/api/suppliers', { method:'POST', body:JSON.stringify(supplierForm) }); setShowSupplier(false); setSupplierForm({ name:'',contactPerson:'',phone:'',email:'',address:'',gstNumber:'' }); await refresh(); }
    catch(e) { setError(e.message); }
  }
  function updateLine(index, key, value) {
    setPurchaseForm(f => ({ ...f, items:f.items.map((line,i) => i === index ? { ...line, [key]:value } : line) }));
  }
  const purchaseTotals = purchaseForm.items.reduce((a,l) => {
    const sub = Number(l.quantity || 0) * Number(l.unitPrice || 0);
    a.sub += sub; a.tax += sub * Number(l.taxPercent || 0) / 100; return a;
  }, { sub:0, tax:0 });
  async function savePurchase(e) {
    e.preventDefault();
    try {
      await request('/api/purchases', { method:'POST', body:JSON.stringify({ ...purchaseForm, supplierId:Number(purchaseForm.supplierId), expectedDate:purchaseForm.expectedDate || null, items:purchaseForm.items.map(x => ({...x, quantity:Number(x.quantity), unitPrice:Number(x.unitPrice), taxPercent:Number(x.taxPercent)})) }) });
      setShowPurchase(false); setPurchaseForm({ supplierId:'', expectedDate:'', invoiceNumber:'', notes:'', items:[blankLine()] }); await refresh();
    } catch(e) { setError(e.message); }
  }
  async function receivePurchase(e) {
    e.preventDefault();
    try {
      await request(`/api/purchases/${receiving.purchase.id}/receive`, { method:'POST', body:JSON.stringify({ lines:receiving.lines.map(x => ({...x, receivedQuantity:Number(x.receivedQuantity)})) }) });
      setReceiving(null); await refresh();
    } catch(e) { setError(e.message); }
  }
  function openReceive(purchase) {
    setReceiving({ purchase, lines:purchase.items.map(item => ({ purchaseItemId:item.id, batchNumber:'', expiryDate:'', receivedQuantity:item.quantity })) });
  }
  return <div className="app-shell">
    <aside className="sidebar">
      <div className="brand"><div className="brand-mark">P</div><div><b>PharmaSmart</b><small>Inventory Suite</small></div></div>
      <div className="nav-label">PURCHASE WORKSPACE</div>
      <button className={tab==='purchases'?'nav active':'nav'} onClick={()=>setTab('purchases')}><ClipboardList size={18}/> Purchases</button>
      <button className={tab==='suppliers'?'nav active':'nav'} onClick={()=>setTab('suppliers')}><Truck size={18}/> Suppliers</button>
      <button className={tab==='stock'?'nav active':'nav'} onClick={()=>setTab('stock')}><Boxes size={18}/> Received Stock</button>
      <div className="sidebar-note"><Activity size={17}/><span>Purchase management<br/><small>Procurement & batch tracking</small></span></div>
    </aside>
    <main className="main">
      <header className="topbar"><div><div className="eyebrow">PHARMASMART / PROCUREMENT</div><h1>{tab==='purchases'?'Purchase Management':tab==='suppliers'?'Supplier Directory':'Received Stock Batches'}</h1><p>Manage medicine procurement, supplier invoices and incoming batches.</p></div><div className="top-actions"><button className="icon-btn" onClick={refresh} title="Refresh"><RefreshCw size={17}/></button>{tab==='purchases'&&<button className="primary" onClick={()=>setShowPurchase(true)}><Plus size={17}/> New Purchase</button>}{tab==='suppliers'&&<button className="primary" onClick={()=>setShowSupplier(true)}><Plus size={17}/> Add Supplier</button>}</div></header>
      {error && <div className="alert"><span>{error}</span><button onClick={()=>setError('')}><X size={16}/></button></div>}
      <section className="stats">
        <div className="stat"><span>Total purchase value</span><b>{money(totals.value)}</b><small>Across all purchase orders</small></div>
        <div className="stat"><span>Pending purchases</span><b>{totals.pending}</b><small>Awaiting stock receiving</small></div>
        <div className="stat"><span>Suppliers</span><b>{suppliers.length}</b><small>Registered suppliers</small></div>
        <div className="stat"><span>Units received</span><b>{totals.stock.toLocaleString('en-IN')}</b><small>Across received batches</small></div>
      </section>
      {loading && <div className="loading">Loading purchase data…</div>}
      {!loading && tab==='purchases' && <section className="panel"><div className="panel-head"><div><h2>Purchase orders</h2><p>Track supplier orders and receive medicine batches.</p></div><span className="count">{purchases.length} orders</span></div>
        <div className="table-wrap"><table><thead><tr><th>Purchase ID</th><th>Supplier</th><th>Purchase date</th><th>Invoice no.</th><th>Amount</th><th>Status</th><th>Action</th></tr></thead><tbody>
          {purchases.map(p=><tr key={p.id}><td><b>{p.purchaseNumber}</b><small>{p.items.length} medicine line(s)</small></td><td>{p.supplier?.name}</td><td>{new Date(p.purchaseDate).toLocaleDateString('en-IN')}</td><td>{p.invoiceNumber||'—'}</td><td><b>{money(p.grandTotal)}</b></td><td><span className={`status ${p.status.toLowerCase()}`}>{p.status}</span></td><td>{p.status==='Received'?<span className="muted">Completed</span>:<button className="small-btn" onClick={()=>openReceive(p)}>Receive stock</button>}</td></tr>)}
          {!purchases.length&&<tr><td colSpan="7" className="empty">No purchases yet. Create your first purchase order.</td></tr>}
        </tbody></table></div></section>}
      {!loading && tab==='suppliers' && <section className="panel"><div className="panel-head"><div><h2>Suppliers</h2><p>Supplier contact and tax details.</p></div><span className="count">{suppliers.length} suppliers</span></div><div className="table-wrap"><table><thead><tr><th>Supplier</th><th>Contact person</th><th>Phone</th><th>Email</th><th>GST number</th><th>Address</th></tr></thead><tbody>{suppliers.map(s=><tr key={s.id}><td><b>{s.name}</b></td><td>{s.contactPerson||'—'}</td><td>{s.phone||'—'}</td><td>{s.email||'—'}</td><td>{s.gstNumber||'—'}</td><td>{s.address||'—'}</td></tr>)}{!suppliers.length&&<tr><td colSpan="6" className="empty">No suppliers found.</td></tr>}</tbody></table></div></section>}
      {!loading && tab==='stock' && <section className="panel"><div className="panel-head"><div><h2>Received stock batches</h2><p>Incoming stock is listed by expiry date to support FEFO stock handling.</p></div><span className="count">{batches.length} batches</span></div><div className="table-wrap"><table><thead><tr><th>Medicine</th><th>Medicine code</th><th>Batch number</th><th>Expiry date</th><th>Available qty.</th><th>Purchase price</th><th>Supplier</th></tr></thead><tbody>{batches.map(b=><tr key={b.id}><td><b>{b.medicineName}</b></td><td>{b.medicineCode||'—'}</td><td>{b.batchNumber}</td><td>{new Date(b.expiryDate).toLocaleDateString('en-IN')}</td><td>{b.availableQuantity}</td><td>{money(b.purchasePrice)}</td><td>{b.supplier?.name}</td></tr>)}{!batches.length&&<tr><td colSpan="7" className="empty">No stock batches received yet.</td></tr>}</tbody></table></div></section>}
      <footer>PharmaSmart Purchase Management <span>•</span> C# Web API + React</footer>
    </main>
    {showSupplier&&<div className="overlay"><form className="modal" onSubmit={saveSupplier}><div className="modal-head"><div><h2>Add supplier</h2><p>Enter supplier details for purchase orders.</p></div><button type="button" className="close" onClick={()=>setShowSupplier(false)}><X/></button></div><div className="form-grid"><label className="full">Supplier name *<input required value={supplierForm.name} onChange={e=>setSupplierForm({...supplierForm,name:e.target.value})}/></label><label>Contact person<input value={supplierForm.contactPerson} onChange={e=>setSupplierForm({...supplierForm,contactPerson:e.target.value})}/></label><label>Phone<input value={supplierForm.phone} onChange={e=>setSupplierForm({...supplierForm,phone:e.target.value})}/></label><label>Email<input type="email" value={supplierForm.email} onChange={e=>setSupplierForm({...supplierForm,email:e.target.value})}/></label><label>GST number<input value={supplierForm.gstNumber} onChange={e=>setSupplierForm({...supplierForm,gstNumber:e.target.value})}/></label><label className="full">Address<input value={supplierForm.address} onChange={e=>setSupplierForm({...supplierForm,address:e.target.value})}/></label></div><div className="modal-actions"><button type="button" className="secondary" onClick={()=>setShowSupplier(false)}>Cancel</button><button className="primary">Save supplier</button></div></form></div>}
    {showPurchase&&<div className="overlay"><form className="modal wide" onSubmit={savePurchase}><div className="modal-head"><div><h2>Create purchase order</h2><p>Add supplier and medicine details.</p></div><button type="button" className="close" onClick={()=>setShowPurchase(false)}><X/></button></div><div className="form-grid"><label>Supplier *<select required value={purchaseForm.supplierId} onChange={e=>setPurchaseForm({...purchaseForm,supplierId:e.target.value})}><option value="">Select supplier</option>{suppliers.map(s=><option key={s.id} value={s.id}>{s.name}</option>)}</select></label><label>Expected delivery<input type="date" value={purchaseForm.expectedDate} onChange={e=>setPurchaseForm({...purchaseForm,expectedDate:e.target.value})}/></label><label>Supplier invoice no.<input value={purchaseForm.invoiceNumber} onChange={e=>setPurchaseForm({...purchaseForm,invoiceNumber:e.target.value})}/></label><label>Notes<input value={purchaseForm.notes} onChange={e=>setPurchaseForm({...purchaseForm,notes:e.target.value})}/></label></div><div className="items-title"><h3>Medicine items</h3><button type="button" className="text-btn" onClick={()=>setPurchaseForm(f=>({...f,items:[...f.items,blankLine()]}))}><Plus size={15}/> Add item</button></div>{purchaseForm.items.map((l,i)=><div className="line-editor" key={i}><label>Medicine name<input required value={l.medicineName} onChange={e=>updateLine(i,'medicineName',e.target.value)}/></label><label>Code<input value={l.medicineCode} onChange={e=>updateLine(i,'medicineCode',e.target.value)}/></label><label>Unit<select value={l.unit} onChange={e=>updateLine(i,'unit',e.target.value)}><option>Strip</option><option>Box</option><option>Bottle</option><option>Piece</option><option>Pack</option></select></label><label>Qty<input required min="0.01" step="0.01" type="number" value={l.quantity} onChange={e=>updateLine(i,'quantity',e.target.value)}/></label><label>Unit price ₹<input required min="0" step="0.01" type="number" value={l.unitPrice} onChange={e=>updateLine(i,'unitPrice',e.target.value)}/></label><label>GST %<input min="0" step="0.01" type="number" value={l.taxPercent} onChange={e=>updateLine(i,'taxPercent',e.target.value)}/></label><button type="button" className="remove-line" disabled={purchaseForm.items.length===1} onClick={()=>setPurchaseForm(f=>({...f,items:f.items.filter((_,j)=>j!==i)}))}><X size={16}/></button></div>)}<div className="totals"><span>Subtotal <b>{money(purchaseTotals.sub)}</b></span><span>GST <b>{money(purchaseTotals.tax)}</b></span><strong>Grand total <b>{money(purchaseTotals.sub+purchaseTotals.tax)}</b></strong></div><div className="modal-actions"><button type="button" className="secondary" onClick={()=>setShowPurchase(false)}>Cancel</button><button className="primary">Create purchase</button></div></form></div>}
    {receiving&&<div className="overlay"><form className="modal wide" onSubmit={receivePurchase}><div className="modal-head"><div><h2>Receive purchase</h2><p>{receiving.purchase.purchaseNumber} · Enter actual batch details.</p></div><button type="button" className="close" onClick={()=>setReceiving(null)}><X/></button></div>{receiving.lines.map((line,i)=>{const item=receiving.purchase.items.find(x=>x.id===line.purchaseItemId);return <div className="receive-line" key={line.purchaseItemId}><b>{item.medicineName}</b><span>Ordered: {item.quantity} {item.unit}</span><label>Batch number<input required value={line.batchNumber} onChange={e=>setReceiving(r=>({...r,lines:r.lines.map((x,j)=>j===i?{...x,batchNumber:e.target.value}:x)}))}/></label><label>Expiry date<input required type="date" min={new Date().toISOString().slice(0,10)} value={line.expiryDate} onChange={e=>setReceiving(r=>({...r,lines:r.lines.map((x,j)=>j===i?{...x,expiryDate:e.target.value}:x)}))}/></label><label>Received qty<input required type="number" min="0.01" step="0.01" value={line.receivedQuantity} onChange={e=>setReceiving(r=>({...r,lines:r.lines.map((x,j)=>j===i?{...x,receivedQuantity:e.target.value}:x)}))}/></label></div>})}<div className="notice">Receiving creates stock batches. Check batch numbers and expiry dates before confirming.</div><div className="modal-actions"><button type="button" className="secondary" onClick={()=>setReceiving(null)}>Cancel</button><button className="primary">Confirm receipt</button></div></form></div>}
  </div>;
}
