import { lazy, Suspense } from 'react'
import { createBrowserRouter, Outlet, RouterProvider } from 'react-router-dom'
import PublicLayout from './components/layout/PublicLayout'
import { Loading } from './components/ui/States'
import { SiteProvider } from './features/site/SiteContext'
import HomePage from './features/home/HomePage'
import NotFoundPage from './features/NotFoundPage'

// Public pages (code-split, except Home which is the landing route)
const AboutPage = lazy(() => import('./features/about/AboutPage'))
const ServicesPage = lazy(() => import('./features/services/ServicesPages').then((m) => ({ default: m.ServicesPage })))
const ServiceDetailPage = lazy(() => import('./features/services/ServicesPages').then((m) => ({ default: m.ServiceDetailPage })))
const ProjectsPage = lazy(() => import('./features/projects/ProjectsPages').then((m) => ({ default: m.ProjectsPage })))
const ProjectDetailPage = lazy(() => import('./features/projects/ProjectsPages').then((m) => ({ default: m.ProjectDetailPage })))
const GalleryPage = lazy(() => import('./features/gallery/GalleryPage'))
const FaqPage = lazy(() => import('./features/faqs/FaqPage'))
const ContactPage = lazy(() => import('./features/contact/ContactPage'))
const PrivacyPage = lazy(() => import('./features/legal/PrivacyPage'))

// Admin (separate bundle, never loaded by visitors)
const AdminRoot = lazy(() => import('./features/admin/AdminRoot'))

const page = (el) => <Suspense fallback={<div style={{ minHeight: '80vh', display: 'grid', placeItems: 'center' }}><Loading /></div>}>{el}</Suspense>

const router = createBrowserRouter([
  {
    element: <SiteProvider><Outlet /></SiteProvider>,
    children: [
      {
        element: <PublicLayout />,
        children: [
          { index: true, element: <HomePage /> },
          { path: 'about', element: page(<AboutPage />) },
          { path: 'services', element: page(<ServicesPage />) },
          { path: 'services/:slug', element: page(<ServiceDetailPage />) },
          { path: 'projects', element: page(<ProjectsPage />) },
          { path: 'projects/:slug', element: page(<ProjectDetailPage />) },
          { path: 'gallery', element: page(<GalleryPage />) },
          { path: 'faqs', element: page(<FaqPage />) },
          { path: 'contact', element: page(<ContactPage />) },
          { path: 'privacy', element: page(<PrivacyPage />) },
          { path: '*', element: <NotFoundPage /> },
        ],
      },
      { path: 'admin/*', element: page(<AdminRoot />) },
    ],
  },
])

export default function App() {
  return <RouterProvider router={router} />
}
