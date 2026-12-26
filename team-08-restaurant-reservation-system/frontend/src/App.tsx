import { Route, Routes } from 'react-router-dom';
import { PublicLayout } from './components/PublicLayout';
import { RequireAdmin, RequireAuth } from './components/ProtectedRoute';
import Home from './pages/Home';
import Tables from './pages/Tables';
import Booking from './pages/Booking';
import Payment from './pages/Payment';
import MyReservations from './pages/MyReservations';
import ReservationDetail from './pages/ReservationDetail';
import Profile from './pages/Profile';
import Login from './pages/Login';
import Register from './pages/Register';
import NotFound from './pages/NotFound';
import AdminLogin from './pages/admin/AdminLogin';
import AdminLayout from './pages/admin/AdminLayout';
import AdminOverview from './pages/admin/AdminOverview';
import AdminTables from './pages/admin/AdminTables';
import AdminZones from './pages/admin/AdminZones';
import AdminReservations from './pages/admin/AdminReservations';
import AdminCustomers from './pages/admin/AdminCustomers';
import AdminCustomerDetail from './pages/admin/AdminCustomerDetail';
import AdminVouchers from './pages/admin/AdminVouchers';
import AdminSettings from './pages/admin/AdminSettings';

export default function App() {
  return (
    <Routes>
      <Route element={<PublicLayout />}>
        <Route path="/" element={<Home />} />
        <Route path="/tables" element={<Tables />} />
        <Route path="/login" element={<Login />} />
        <Route path="/register" element={<Register />} />
        <Route element={<RequireAuth />}>
          <Route path="/booking" element={<Booking />} />
          <Route path="/payment/:draftId" element={<Payment />} />
          <Route path="/reservations" element={<MyReservations />} />
          <Route path="/reservations/:id" element={<ReservationDetail />} />
          <Route path="/profile" element={<Profile />} />
        </Route>
      </Route>

      <Route path="/admin/login" element={<AdminLogin />} />
      <Route element={<RequireAdmin />}>
        <Route path="/admin" element={<AdminLayout />}>
          <Route index element={<AdminOverview />} />
          <Route path="tables" element={<AdminTables />} />
          <Route path="zones" element={<AdminZones />} />
          <Route path="reservations" element={<AdminReservations />} />
          <Route path="customers" element={<AdminCustomers />} />
          <Route path="customers/:id" element={<AdminCustomerDetail />} />
          <Route path="vouchers" element={<AdminVouchers />} />
          <Route path="settings" element={<AdminSettings />} />
        </Route>
      </Route>

      <Route path="*" element={<NotFound />} />
    </Routes>
  );
}
