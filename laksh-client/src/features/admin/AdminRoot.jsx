import { Route, Routes } from 'react-router-dom'
import { AuthProvider, RequireAuth } from './auth/AuthContext'
import LoginPage from './auth/LoginPage'
import AdminLayout from './AdminLayout'
import DashboardPage from './DashboardPage'
import { EnquiriesPage, EnquiryDetailPage } from './enquiries/EnquiriesPages'
import { ProjectEditPage, ProjectsListPage } from './projects/ProjectsAdmin'
import { ServiceEditPage, ServicesListPage } from './services/ServicesAdmin'
import GalleryAdminPage from './gallery/GalleryAdmin'
import { FaqsAdminPage, TestimonialsAdminPage } from './faqs/ContentAdmin'
import SettingsPage from './settings/SettingsPage'
import { AccountPage, UsersPage } from './users/UsersPages'
import NotFoundPage from '../NotFoundPage'

export default function AdminRoot() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="login" element={<LoginPage />} />
        <Route element={<RequireAuth><AdminLayout /></RequireAuth>}>
          <Route index element={<DashboardPage />} />
          <Route path="enquiries" element={<EnquiriesPage />} />
          <Route path="enquiries/:id" element={<EnquiryDetailPage />} />
          <Route path="projects" element={<ProjectsListPage />} />
          <Route path="projects/:id" element={<ProjectEditPage />} />
          <Route path="services" element={<ServicesListPage />} />
          <Route path="services/:id" element={<ServiceEditPage />} />
          <Route path="gallery" element={<GalleryAdminPage />} />
          <Route path="faqs" element={<FaqsAdminPage />} />
          <Route path="testimonials" element={<TestimonialsAdminPage />} />
          <Route path="settings" element={<SettingsPage />} />
          <Route path="users" element={<RequireAuth adminOnly><UsersPage /></RequireAuth>} />
          <Route path="account" element={<AccountPage />} />
          <Route path="*" element={<NotFoundPage />} />
        </Route>
      </Routes>
    </AuthProvider>
  )
}
