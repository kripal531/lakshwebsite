import { api } from './apiClient'

/** Public website endpoints. Presentation components never call axios directly. */
export const publicApi = {
  siteSettings: () => api.get('/api/site-settings/public'),
  services: () => api.get('/api/services'),
  service: (slug) => api.get(`/api/services/${encodeURIComponent(slug)}`),
  projects: (params) => api.get('/api/projects', params),
  project: (slug) => api.get(`/api/projects/${encodeURIComponent(slug)}`),
  projectCategories: () => api.get('/api/project-categories'),
  gallery: (category) => api.get('/api/gallery', category ? { category } : undefined),
  galleryCategories: () => api.get('/api/gallery/categories'),
  faqs: () => api.get('/api/faqs'),
  testimonials: () => api.get('/api/testimonials'),
  submitEnquiry: (payload) => api.postWithMessage('/api/enquiries', payload),
}
