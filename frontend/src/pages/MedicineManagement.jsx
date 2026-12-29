import { useEffect, useMemo, useState } from 'react'
import { api } from '../api/client'
import MedicineCatalogPanel from '../components/MedicineCatalogPanel'

const emptyMedicine = {
    name: '',
    genericName: '',
    brandName: '',
    categoryId: '',
    manufacturerId: '',
    strength: '',
    dosageForm: '',
    customDosageForm: '',
    schedule: 'OTC',
    barcode: '',
    productCode: '',
    reorderLevel: '0',
    unitPrice: '',
    requiresPrescription: false,
    description: '',
    hsnCode: '',
    gstRate: '0',
    packSize: '1',
    ingredients: [],
    units: []
}

const money = new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR' })
const dosageForms = ['Tablet', 'Capsule', 'Syrup', 'Suspension', 'Solution', 'Drops', 'Injection', 'Cream', 'Ointment', 'Gel', 'Inhaler', 'Powder']
const ingredientStrengthUnits = ['mg', 'mcg', 'g', 'mg/mL', 'mcg/mL', 'IU', 'IU/mL', 'mEq', '%']
const tabs = [
    { id: 'medicines', label: 'Medicines' },
    { id: 'categories', label: 'Categories' },
    { id: 'manufacturers', label: 'Manufacturers' },
    { id: 'ingredients', label: 'Active ingredients' },
    { id: 'units', label: 'Medicine units' }
]

export default function MedicineManagement() {
    const [activeTab, setActiveTab] = useState('medicines')
    const [medicines, setMedicines] = useState([])
    const [catalog, setCatalog] = useState({ categories: [], manufacturers: [], ingredients: [], units: [] })
    const [loading, setLoading] = useState(true)
    const [saving, setSaving] = useState(false)
    const [error, setError] = useState('')
    const [notice, setNotice] = useState('')
    const [search, setSearch] = useState('')
    const [formOpen, setFormOpen] = useState(false)
    const [editingId, setEditingId] = useState(null)
    const [form, setForm] = useState(emptyMedicine)

    const refresh = async () => {
        const [medicineList, categories, manufacturers, ingredients, units] = await Promise.all([
            api('/medicines'),
            api('/medicine-catalog/categories'),
            api('/medicine-catalog/manufacturers'),
            api('/medicine-catalog/ingredients'),
            api('/medicine-catalog/units')
        ])
        setMedicines(medicineList)
        setCatalog({ categories, manufacturers, ingredients, units })
    }

    useEffect(() => {
        let active = true
        refresh()
            .catch((err) => { if (active) setError(err.message) })
            .finally(() => { if (active) setLoading(false) })
        return () => { active = false }
    }, [])

    const filteredMedicines = useMemo(() => {
        const term = search.trim().toLowerCase()
        if (!term) return medicines
        return medicines.filter((medicine) => [
            medicine.name,
            medicine.genericName,
            medicine.brandName,
            medicine.categoryName,
            medicine.manufacturerName,
            ...medicine.ingredients.map((ingredient) => ingredient.name)
        ].some((value) => value?.toLowerCase().includes(term)))
    }, [medicines, search])

    const newForm = () => ({
        ...emptyMedicine,
        categoryId: String(catalog.categories.find((item) => item.isActive)?.id ?? ''),
        units: catalog.units.some((item) => item.isActive) ? [{
            medicineUnitId: String(catalog.units.find((item) => item.isActive).id),
            conversionFactor: '1',
            price: '',
            isBaseUnit: true,
            isSellable: true
        }] : []
    })

    const changeTab = async (tabId) => {
        setActiveTab(tabId)
        setError('')
        setNotice('')
        if (tabId === 'medicines') {
            setLoading(true)
            try {
                await refresh()
            } catch (err) {
                setError(err.message)
            } finally {
                setLoading(false)
            }
        }
    }

    const openNewForm = () => {
        setEditingId(null)
        setForm(newForm())
        setError('')
        setNotice('')
        setFormOpen(true)
    }

    const openEditForm = (medicine) => {
        setEditingId(medicine.id)
        setForm({
            name: medicine.name,
            genericName: medicine.genericName ?? '',
            brandName: medicine.brandName ?? '',
            categoryId: String(medicine.categoryId),
            manufacturerId: medicine.manufacturerId ? String(medicine.manufacturerId) : '',
            strength: medicine.strength,
            dosageForm: dosageForms.includes(medicine.dosageForm) ? medicine.dosageForm : 'Other',
            customDosageForm: dosageForms.includes(medicine.dosageForm) ? '' : medicine.dosageForm,
            schedule: medicine.schedule,
            barcode: medicine.barcode ?? '',
            productCode: medicine.productCode ?? '',
            reorderLevel: String(medicine.reorderLevel),
            unitPrice: String(medicine.unitPrice),
            requiresPrescription: medicine.requiresPrescription,
            description: medicine.description ?? '',
            hsnCode: medicine.hsnCode ?? '',
            gstRate: String(medicine.gstRate ?? 0),
            packSize: String(medicine.packSize ?? 1),
            ingredients: medicine.ingredients.map((item) => ({
                activeIngredientId: String(item.activeIngredientId),
                strength: String(item.strength),
                strengthUnit: ingredientStrengthUnits.includes(item.strengthUnit) ? item.strengthUnit : 'Other',
                customStrengthUnit: ingredientStrengthUnits.includes(item.strengthUnit) ? '' : item.strengthUnit
            })),
            units: medicine.units.map((item) => ({
                medicineUnitId: String(item.medicineUnitId),
                conversionFactor: String(item.conversionFactor),
                price: String(item.price),
                isBaseUnit: item.isBaseUnit,
                isSellable: item.isSellable
            }))
        })
        setError('')
        setNotice('')
        setFormOpen(true)
    }

    const closeForm = () => {
        setFormOpen(false)
        setEditingId(null)
        setForm(emptyMedicine)
        setError('')
    }

    const addIngredient = () => setForm((current) => ({
        ...current,
        ingredients: [...current.ingredients, {
            activeIngredientId: String(catalog.ingredients[0]?.id ?? ''),
            strength: '',
            strengthUnit: 'mg',
            customStrengthUnit: ''
        }]
    }))

    const addUnit = () => setForm((current) => ({
        ...current,
        units: [...current.units, {
            medicineUnitId: String(catalog.units.find((item) => item.isActive)?.id ?? ''),
            conversionFactor: '1',
            price: '',
            isBaseUnit: current.units.length === 0,
            isSellable: true
        }]
    }))

    const updateMapping = (collection, index, field, value) => setForm((current) => {
        const mappings = current[collection].map((item, itemIndex) => itemIndex === index ? { ...item, [field]: value } : item)
        const next = { ...current, [collection]: mappings }
        if (collection === 'units' && field === 'price' && current.units[index]?.isBaseUnit)
            next.unitPrice = value
        return next
    })

    const setBaseUnit = (index, checked) => setForm((current) => {
        const units = current.units.map((unit, unitIndex) => ({
            ...unit,
            isBaseUnit: unitIndex === index ? checked : checked ? false : unit.isBaseUnit
        }))
        const baseUnit = units.find((unit) => unit.isBaseUnit)
        return { ...current, units, unitPrice: baseUnit?.price ?? current.unitPrice }
    })

    const removeUnit = (index) => setForm((current) => {
        const units = current.units.filter((_, itemIndex) => itemIndex !== index)
        if (current.units[index]?.isBaseUnit && units.length > 0) units[0].isBaseUnit = true
        return { ...current, units, unitPrice: units.find((unit) => unit.isBaseUnit)?.price ?? '' }
    })

    const handleSubmit = async (event) => {
        event.preventDefault()
        setError('')
        setNotice('')

        const requiredFields = [
            ['Medicine name', form.name, 2],
            ['Generic name', form.genericName, 1],
            ['Brand name', form.brandName, 1],
            ['Strength', form.strength, 1],
            ['Barcode', form.barcode, 1]
        ]
        const invalidField = requiredFields.find(([, value, minimum]) => value.trim().length < minimum)
        if (invalidField) {
            setError(`${invalidField[0]} is required${invalidField[2] > 1 ? ` and must be at least ${invalidField[2]} characters` : ''}.`)
            return
        }
        if (!form.categoryId) {
            setError('Select a category. Add an active category first if the list is empty.')
            return
        }
        if (!form.manufacturerId) {
            setError('Select an active manufacturer. Add one in the Manufacturers tab if the list is empty.')
            return
        }
        const dosageForm = form.dosageForm === 'Other' ? form.customDosageForm.trim() : form.dosageForm.trim()
        if (!dosageForm || dosageForm.length > 80) {
            setError('Select a dosage form or enter an Other value up to 80 characters.')
            return
        }

        if (!form.reorderLevel.trim()) {
            setError('Reorder level is required.')
            return
        }
        const unitPrice = Number(form.unitPrice)
        if (!Number.isFinite(unitPrice) || unitPrice < 0.01 || unitPrice > 100000000) {
            setError('Unit price must be between 0.01 and 100,000,000.')
            return
        }
        const reorderLevel = Number(form.reorderLevel)
        if (!Number.isFinite(reorderLevel) || reorderLevel < 0 || reorderLevel > 100000000) {
            setError('Reorder level must be between 0 and 100,000,000.')
            return
        }
        if (form.units.length === 0 || form.units.filter((unit) => unit.isBaseUnit).length !== 1) {
            setError('Add at least one medicine unit and mark exactly one as the base unit.')
            return
        }
        if (Number(form.units.find((unit) => unit.isBaseUnit)?.conversionFactor) !== 1) {
            setError('The base selling unit must have a conversion factor of exactly 1.')
            return
        }
        if (form.units.some((unit) => !unit.medicineUnitId || Number(unit.conversionFactor) <= 0 || Number(unit.price) < 0.01)) {
            setError('Each medicine unit needs a unit, positive conversion factor, and price.')
            return
        }
        if (form.ingredients.some((item) => !item.activeIngredientId || Number(item.strength) <= 0
            || !(item.strengthUnit === 'Other' ? item.customStrengthUnit : item.strengthUnit)?.trim())) {
            setError('Each active ingredient needs a valid strength and strength unit.')
            return
        }
        if (new Set(form.ingredients.map((item) => item.activeIngredientId)).size !== form.ingredients.length) {
            setError('Select each active ingredient only once.')
            return
        }
        if (new Set(form.units.map((item) => item.medicineUnitId)).size !== form.units.length) {
            setError('Select each medicine unit only once.')
            return
        }

        const payload = {
            name: form.name.trim(),
            genericName: form.genericName.trim() || null,
            brandName: form.brandName.trim() || null,
            categoryId: Number(form.categoryId),
            manufacturerId: form.manufacturerId ? Number(form.manufacturerId) : null,
            strength: form.strength.trim(),
            dosageForm,
            schedule: form.schedule,
            barcode: form.barcode.trim() || null,
            productCode: form.productCode.trim() || null,
            reorderLevel,
            unitPrice,
            requiresPrescription: form.requiresPrescription,
            description: form.description.trim() || null,
            hsnCode: form.hsnCode.trim() || null,
            gstRate: Number(form.gstRate),
            packSize: Number(form.packSize),
            ingredients: form.ingredients.map((item) => ({
                activeIngredientId: Number(item.activeIngredientId),
                strength: Number(item.strength),
                strengthUnit: (item.strengthUnit === 'Other' ? item.customStrengthUnit : item.strengthUnit).trim()
            })),
            units: form.units.map((item) => ({
                medicineUnitId: Number(item.medicineUnitId),
                conversionFactor: Number(item.conversionFactor),
                price: Number(item.price),
                isBaseUnit: item.isBaseUnit,
                isSellable: item.isSellable
            }))
        }

        setSaving(true)
        try {
            await api(editingId ? `/medicines/${editingId}` : '/medicines', {
                method: editingId ? 'PUT' : 'POST',
                body: payload
            })
            await refresh()
            setNotice(editingId ? 'Medicine updated.' : 'Medicine added.')
            closeForm()
        } catch (err) {
            setError(err.message)
        } finally {
            setSaving(false)
        }
    }

    const deleteMedicine = async (medicine) => {
        if (!window.confirm(`Delete ${medicine.name}? This cannot be undone.`)) return
        setError('')
        setNotice('')
        try {
            await api(`/medicines/${medicine.id}`, { method: 'DELETE' })
            setMedicines((current) => current.filter((item) => item.id !== medicine.id))
            setNotice('Medicine deleted.')
        } catch (err) {
            setError(err.message)
        }
    }

    return (
        <section className="space-y-6">
            <div>
                <h1 className="text-2xl font-bold">Medicine management</h1>
                <p className="mt-1 text-slate-600">Manage the medicine catalogue and its reusable reference data.</p>
            </div>

            <nav className="flex flex-wrap gap-2 border-b border-slate-200" aria-label="Medicine management sections">
                {tabs.map((tab) => (
                    <button key={tab.id} type="button" className={`border-b-2 px-3 py-2 text-sm font-medium ${activeTab === tab.id ? 'border-brand text-brand' : 'border-transparent text-slate-600 hover:text-slate-900'}`} onClick={() => changeTab(tab.id)}>
                        {tab.label}
                    </button>
                ))}
            </nav>

            {error && <p role="alert" className="rounded-md bg-red-50 p-3 text-sm text-red-700">{error}</p>}
            {notice && <p role="status" className="rounded-md bg-green-50 p-3 text-sm text-green-800">{notice}</p>}

            {activeTab === 'medicines' ? (
                <>
                    <div className="flex flex-wrap items-center justify-between gap-4">
                        <div>
                            <h2 className="text-xl font-semibold">Medicine catalogue</h2>
                            <p className="mt-1 text-sm text-slate-600">Maintain product details, composition, and selling units.</p>
                        </div>
                        <button type="button" className="btn w-auto" onClick={openNewForm}>Add medicine</button>
                    </div>

                    {formOpen && (
                        <form onSubmit={handleSubmit} className="space-y-5 rounded-xl border border-slate-200 bg-white p-5 md:p-6">
                            <div className="flex items-center justify-between gap-3">
                                <h3 className="text-lg font-semibold">{editingId ? 'Edit medicine' : 'New medicine'}</h3>
                                <button type="button" className="text-sm text-slate-600 hover:text-slate-900" onClick={closeForm}>Cancel</button>
                            </div>

                            <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
                                <label className="block text-sm font-medium">Medicine name <span className="text-red-600">*</span><input className="input" required minLength={2} maxLength={150} value={form.name} onChange={(event) => setForm((current) => ({ ...current, name: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Generic name<span className="text-red-600">*</span><input className="input" required maxLength={150} value={form.genericName} onChange={(event) => setForm((current) => ({ ...current, genericName: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Brand name<span className="text-red-600">*</span><input className="input" required maxLength={150} value={form.brandName} onChange={(event) => setForm((current) => ({ ...current, brandName: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Category <span className="text-red-600">*</span><select className="input" required value={form.categoryId} onChange={(event) => setForm((current) => ({ ...current, categoryId: event.target.value }))}><option value="">Select category</option>{catalog.categories.filter((item) => item.isActive || item.id === Number(form.categoryId)).map((item) => <option key={item.id} value={item.id}>{item.name}{item.isActive ? '' : ' (inactive)'}</option>)}</select></label>
                                <label className="block text-sm font-medium">Manufacturer<span className="text-red-600">*</span><select className="input" required value={form.manufacturerId} onChange={(event) => setForm((current) => ({ ...current, manufacturerId: event.target.value }))}><option value="">Select manufacturer</option>{catalog.manufacturers.filter((item) => item.isActive || item.id === Number(form.manufacturerId)).map((item) => <option key={item.id} value={item.id}>{item.name}{item.isActive ? '' : ' (inactive)'}</option>)}</select></label>
                                <label className="block text-sm font-medium">Prescription category<span className="text-red-600">*</span><select className="input" required value={form.schedule} onChange={(event) => setForm((current) => ({ ...current, schedule: event.target.value }))}><option value="OTC">OTC</option><option value="H">H</option><option value="H1">H1</option><option value="X">X</option></select></label>
                                {/* <label className="block text-sm font-medium">Strength <span className="text-red-600">*</span><input className="input" required maxLength={100} placeholder="e.g. 500 mg" value={form.strength} onChange={(event) => setForm((current) => ({ ...current, strength: event.target.value }))} /></label> */}
                                <label className="block text-sm font-medium">Strength <span className="text-red-600">*</span><input className="input" required maxLength={100} placeholder="e.g. 500 mg" value={form.strength} onChange={(event) => setForm((current) => ({ ...current, strength: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Dosage form <span className="text-red-600">*</span><select className="input" required value={form.dosageForm} onChange={(event) => setForm((current) => ({ ...current, dosageForm: event.target.value, customDosageForm: event.target.value === 'Other' ? current.customDosageForm : '' }))}><option value="">Select dosage form</option>{dosageForms.map((dosageForm) => <option key={dosageForm} value={dosageForm}>{dosageForm}</option>)}<option value="Other">Other</option></select>{form.dosageForm === 'Other' && <input className="input" required minLength={1} maxLength={80} placeholder="Enter dosage form" value={form.customDosageForm} onChange={(event) => setForm((current) => ({ ...current, customDosageForm: event.target.value }))} />}</label>
                                <label className="block text-sm font-medium">Barcode<span className="text-red-600">*</span><input className="input" required maxLength={80} pattern="[A-Za-z0-9-]{1,80}" title="Use letters, numbers, and hyphens only." value={form.barcode} onChange={(event) => setForm((current) => ({ ...current, barcode: event.target.value }))} /></label>
                                {/* <label className="block text-sm font-medium">Product code<input className="input" maxLength={80} value={form.productCode} onChange={(event) => setForm((current) => ({ ...current, productCode: event.target.value }))} /></label> */}
                                <label className="block text-sm font-medium">Reorder level<span className="text-red-600">*</span><input className="input" required type="number" min="0" max="100000000" step="0.001" value={form.reorderLevel} onChange={(event) => setForm((current) => ({ ...current, reorderLevel: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Base unit price (INR) <span className="text-red-600">*</span><input className="input"  type="number" min="0.01" max="100000000" step="0.01" required value={form.unitPrice} onChange={(event) => setForm((current) => ({ ...current, unitPrice: event.target.value, units: current.units.map((unit) => unit.isBaseUnit ? { ...unit, price: event.target.value } : unit) }))} /></label>
                                <label className="block text-sm font-medium">GST rate (%)<input className="input" type="number" min="0" max="100" step="0.01" value={form.gstRate} onChange={(event) => setForm((current) => ({ ...current, gstRate: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">HSN code<input className="input" maxLength="20" value={form.hsnCode} onChange={(event) => setForm((current) => ({ ...current, hsnCode: event.target.value }))} /></label>
                                <label className="block text-sm font-medium">Units per pack<input className="input" type="number" min="1" max="100000" step="1" value={form.packSize} onChange={(event) => setForm((current) => ({ ...current, packSize: event.target.value }))} /></label>
                            </div>

                            <label className="flex items-center gap-2 text-sm font-medium"><input type="checkbox" checked={form.requiresPrescription} onChange={(event) => setForm((current) => ({ ...current, requiresPrescription: event.target.checked }))} />Prescription required</label>
                            <label className="block text-sm font-medium">Description <span>(Optional)</span> <textarea className="input min-h-20" maxLength={1000} value={form.description} onChange={(event) => setForm((current) => ({ ...current, description: event.target.value }))} /></label>

                            <div className="space-y-3 border-t border-slate-200 pt-4">
                                <div className="flex items-center justify-between gap-3"><h4 className="font-semibold">Active ingredient composition</h4><button type="button" className="text-sm font-medium text-brand hover:underline" onClick={addIngredient} disabled={catalog.ingredients.length === 0}>Add ingredient</button></div>
                                {form.ingredients.length === 0 && <p className="text-sm text-slate-500">No ingredients linked. Add active ingredients in the Active ingredients tab first.</p>}
                                {form.ingredients.map((item, index) => (
                                    <div key={index} className="grid items-end gap-3 sm:grid-cols-[2fr_1fr_1fr_auto]">
                                        <label className="block text-sm font-medium">Ingredient<select className="input" required value={item.activeIngredientId} onChange={(event) => updateMapping('ingredients', index, 'activeIngredientId', event.target.value)}><option value="">Select ingredient</option>{catalog.ingredients.map((ingredient) => <option key={ingredient.id} value={ingredient.id}>{ingredient.name}</option>)}</select></label>
                                        <label className="block text-sm font-medium">Strength<input className="input" type="number" min="0.001" step="0.001" required value={item.strength} onChange={(event) => updateMapping('ingredients', index, 'strength', event.target.value)} /></label>
                                        <label className="block text-sm font-medium">Strength unit<select className="input" required value={item.strengthUnit} onChange={(event) => setForm((current) => ({ ...current, ingredients: current.ingredients.map((ingredient, ingredientIndex) => ingredientIndex === index ? { ...ingredient, strengthUnit: event.target.value, customStrengthUnit: event.target.value === 'Other' ? ingredient.customStrengthUnit : '' } : ingredient) }))}><option value="">Select strength unit</option>{ingredientStrengthUnits.map((unit) => <option key={unit} value={unit}>{unit}</option>)}<option value="Other">Other</option></select>{item.strengthUnit === 'Other' && <input className="input" required maxLength={30} placeholder="Enter strength unit" value={item.customStrengthUnit} onChange={(event) => updateMapping('ingredients', index, 'customStrengthUnit', event.target.value)} />}</label>
                                        <button type="button" className="mb-2 text-sm font-medium text-red-700 hover:underline" onClick={() => setForm((current) => ({ ...current, ingredients: current.ingredients.filter((_, itemIndex) => itemIndex !== index) }))}>Remove</button>
                                    </div>
                                ))}
                            </div>

                            <div className="space-y-3 border-t border-slate-200 pt-4">
                                <div className="flex items-center justify-between gap-3"><h4 className="font-semibold">Medicine selling units</h4><button type="button" className="text-sm font-medium text-brand hover:underline" onClick={addUnit} disabled={!catalog.units.some((item) => item.isActive)}>Add unit</button></div>
                                {form.units.length === 0 && <p className="text-sm text-red-700">At least one unit is required. Add unit types in the Medicine units tab first.</p>}
                                {form.units.map((item, index) => (
                                    <div key={index} className="grid items-end gap-3 sm:grid-cols-2 lg:grid-cols-[2fr_1fr_1fr_1fr_auto_auto]">
                                        <label className="block text-sm font-medium">Unit<select className="input" required value={item.medicineUnitId} onChange={(event) => updateMapping('units', index, 'medicineUnitId', event.target.value)}><option value="">Select unit</option>{catalog.units.filter((unit) => unit.isActive || unit.id === Number(item.medicineUnitId)).map((unit) => <option key={unit.id} value={unit.id}>{unit.name}{unit.abbreviation ? ` (${unit.abbreviation})` : ''}</option>)}</select></label>
                                        <label className="block text-sm font-medium">Base units in pack<input className="input" type="number" min="0.001" step="0.001" required value={item.conversionFactor} onChange={(event) => updateMapping('units', index, 'conversionFactor', event.target.value)} /></label>
                                        <label className="block text-sm font-medium">Selling price (INR)<input className="input" type="number" min="0.01" step="0.01" required value={item.price} onChange={(event) => updateMapping('units', index, 'price', event.target.value)} /></label>
                                        <label className="mb-2 flex items-center gap-2 text-sm"><input type="checkbox" checked={item.isBaseUnit} onChange={(event) => setBaseUnit(index, event.target.checked)} />Base unit</label>
                                        <label className="mb-2 flex items-center gap-2 text-sm"><input type="checkbox" checked={item.isSellable} onChange={(event) => updateMapping('units', index, 'isSellable', event.target.checked)} />Sellable</label>
                                        <button type="button" className="mb-2 text-sm font-medium text-red-700 hover:underline" onClick={() => removeUnit(index)}>Remove</button>
                                    </div>
                                ))}
                            </div>

                            <button type="submit" className="btn sm:w-auto" disabled={saving}>{saving ? 'Saving…' : editingId ? 'Save changes' : 'Add medicine'}</button>
                        </form>
                    )}

                    <div className="rounded-xl border border-slate-200 bg-white">
                        <div className="flex flex-wrap items-center justify-between gap-3 border-b border-slate-200 p-4">
                            <h3 className="font-semibold">Medicine list <span className="text-sm font-normal text-slate-500">({filteredMedicines.length})</span></h3>
                            <label className="sr-only" htmlFor="medicine-search">Search medicines</label>
                            <input id="medicine-search" className="input mt-0 w-full sm:max-w-xs" type="search" placeholder="Search medicine, category, ingredient…" value={search} onChange={(event) => setSearch(event.target.value)} />
                        </div>
                        {loading ? <p className="p-6 text-slate-600">Loading medicine data…</p> : filteredMedicines.length === 0 ? (
                            <p className="p-6 text-slate-600">{medicines.length ? 'No medicines match your search.' : 'No medicines added yet.'}</p>
                        ) : (
                            <div className="overflow-x-auto">
                                <table className="w-full min-w-[1150px] text-left text-sm">
                                    <thead className="bg-slate-50 text-slate-600"><tr><th className="px-4 py-3 font-medium">Medicine</th><th className="px-4 py-3 font-medium">Category / manufacturer</th><th className="px-4 py-3 font-medium">Composition</th><th className="px-4 py-3 font-medium">Selling units</th><th className="px-4 py-3 font-medium">Schedule</th><th className="px-4 py-3 font-medium">Base price</th><th className="px-4 py-3 font-medium">Actions</th></tr></thead>
                                    <tbody className="divide-y divide-slate-100">{filteredMedicines.map((medicine) => (
                                        <tr key={medicine.id}>
                                            <td className="px-4 py-3"><div className="font-medium">{medicine.name}</div><div className="text-slate-500">{medicine.brandName || medicine.genericName || '—'} · {medicine.strength} · {medicine.dosageForm}</div></td>
                                            <td className="px-4 py-3">{medicine.categoryName}<div className="text-slate-500">{medicine.manufacturerName || '—'}</div></td>
                                            <td className="px-4 py-3">{medicine.ingredients.length ? medicine.ingredients.map((ingredient) => `${ingredient.name} ${ingredient.strength} ${ingredient.strengthUnit}`).join(', ') : '—'}</td>
                                            <td className="px-4 py-3">{medicine.units.map((unit) => `${unit.name} (${unit.conversionFactor} base units): ${money.format(unit.price)}${unit.isBaseUnit ? ' (base)' : ''}`).join(', ')}</td>
                                            <td className="px-4 py-3">{medicine.schedule}{medicine.requiresPrescription && <div className="text-amber-800">Prescription</div>}</td>
                                            <td className="px-4 py-3">{money.format(medicine.unitPrice)}</td>
                                            <td className="px-4 py-3"><div className="flex gap-3"><button type="button" className="font-medium text-brand hover:underline" onClick={() => openEditForm(medicine)}>Edit</button><button type="button" className="font-medium text-red-700 hover:underline" onClick={() => deleteMedicine(medicine)}>Delete</button></div></td>
                                        </tr>
                                    ))}</tbody>
                                </table>
                            </div>
                        )}
                    </div>
                </>
            ) : <MedicineCatalogPanel key={activeTab} resource={activeTab} />}
        </section>
    )
}
