import { Navigate, Route, Routes } from 'react-router-dom'
import { GuestRoute, ProtectedRoute, RoleRoute } from './components/Guards'
import Layout from './components/Layout'
import Dashboard from './pages/Dashboard'
import Login from './pages/Login'
import MedicineManagement from './pages/MedicineManagement'
import Profile from './pages/Profile'
import Register from './pages/Register'
import Inventory from './pages/Inventory'
import ExpiryManagement from './pages/ExpiryManagement'
import Purchasing from './pages/Purchasing'
import SalesBilling from './pages/SalesBilling'
import PrescriptionManagement from './pages/PrescriptionManagement'
import GenericAlternatives from './pages/GenericAlternatives'
import Reports from './pages/Reports'
import OperationsHub from './pages/OperationsHub'

export default function App() {
  return (
    <Routes>
      <Route element={<GuestRoute />}>
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
      </Route>
      <Route element={<ProtectedRoute />}>
        <Route element={<Layout />}>
          <Route path="/" element={<Dashboard />} />
          <Route path="/medicines" element={<MedicineManagement />} />
          <Route path="/inventory" element={<Inventory />} />
          <Route path="/sales" element={<SalesBilling />} />
          <Route path="/prescriptions" element={<PrescriptionManagement />} />
          <Route path="/alternatives" element={<GenericAlternatives />} />
          <Route path="/reports" element={<Reports />} />
          <Route path="/notifications" element={<OperationsHub mode="notifications" />} />
          <Route path="/profile" element={<Profile />} />
          <Route element={<RoleRoute roles={['Admin', 'Inventory Manager']} />}>
            <Route path="/suppliers" element={<Purchasing mode="suppliers" />} />
            <Route path="/purchases" element={<Purchasing mode="purchases" />} />
          </Route>
          <Route element={<RoleRoute roles={['Admin', 'Inventory Manager', 'Pharmacist']} />}>
            <Route path="/expiry" element={<ExpiryManagement />} />
          </Route>
          <Route element={<RoleRoute roles={['Admin', 'Pharmacist']} />}>
            <Route path="/compliance" element={<OperationsHub mode="compliance" />} />
          </Route>
          <Route element={<RoleRoute roles={['Admin']} />}>
            <Route path="/admin" element={<OperationsHub mode="admin" />} />
          </Route>
        </Route>
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
