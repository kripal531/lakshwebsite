import { api, http } from './apiClient'

const crud = (base) => ({
  list: (params) => api.get(base, params),
  get: (id) => api.get(`${base}/${id}`),
  create: (body) => api.post(base, body),
  update: (id, body) => api.put(`${base}/${id}`, body),
  remove: (id) => api.del(`${base}/${id}`),
})

const upload = (url, files, extra = {}, onProgress) => {
  const fd = new FormData()
  for (const f of files) fd.append('files', f)
  Object.entries(extra).forEach(([k, v]) => v !== undefined && v !== null && v !== '' && fd.append(k, v))
  return http
    .post(url, fd, { onUploadProgress: (e) => onProgress?.(e.total ? Math.round((e.loaded / e.total) * 100) : 0), timeout: 180000 })
    .then((r) => r.data.data)
}

export const adminApi = {
  auth: {
    login: (body) => api.post('/api/admin/auth/login', body),
    logout: () => api.post('/api/admin/auth/logout'),
    me: () => api.get('/api/admin/auth/me'),
    changePassword: (body) => api.post('/api/admin/auth/change-password', body),
  },
  dashboard: () => api.get('/api/admin/dashboard'),
  services: { ...crud('/api/admin/services'), reorder: (ids) => api.put('/api/admin/services/reorder', { orderedIds: ids }) },
  projectCategories: crud('/api/admin/project-categories'),
  projects: {
    ...crud('/api/admin/projects'),
    publish: (id, value) => api.patch(`/api/admin/projects/${id}/publish`, { value }),
    feature: (id, value) => api.patch(`/api/admin/projects/${id}/feature`, { value }),
    status: (id, status) => api.patch(`/api/admin/projects/${id}/status`, { status }),
    uploadImages: (id, files, onProgress) => upload(`/api/admin/projects/${id}/images`, files, {}, onProgress),
    updateImage: (id, imageId, body) => api.put(`/api/admin/projects/${id}/images/${imageId}`, body),
    deleteImage: (id, imageId) => api.del(`/api/admin/projects/${id}/images/${imageId}`),
    reorderImages: (id, ids) => api.put(`/api/admin/projects/${id}/images/reorder`, { orderedIds: ids }),
    setCover: (id, imageId) => api.put(`/api/admin/projects/${id}/images/${imageId}/cover`),
  },
  gallery: {
    list: (category) => api.get('/api/admin/gallery', category ? { category } : undefined),
    upload: (files, categoryId, onProgress) => upload('/api/admin/gallery', files, { categoryId }, onProgress),
    update: (id, body) => api.put(`/api/admin/gallery/${id}`, body),
    remove: (id) => api.del(`/api/admin/gallery/${id}`),
    reorder: (ids) => api.put('/api/admin/gallery/reorder', { orderedIds: ids }),
    categories: {
      list: () => api.get('/api/admin/gallery/categories'),
      create: (body) => api.post('/api/admin/gallery/categories', body),
      update: (id, body) => api.put(`/api/admin/gallery/categories/${id}`, body),
      remove: (id) => api.del(`/api/admin/gallery/categories/${id}`),
    },
  },
  faqs: crud('/api/admin/faqs'),
  testimonials: crud('/api/admin/testimonials'),
  enquiries: {
    list: (params) => api.get('/api/admin/enquiries', params),
    get: (id) => api.get(`/api/admin/enquiries/${id}`),
    status: (id, status) => api.patch(`/api/admin/enquiries/${id}/status`, { status }),
    addNote: (id, note) => api.post(`/api/admin/enquiries/${id}/notes`, { note }),
    remove: (id) => api.del(`/api/admin/enquiries/${id}`),
    exportCsv: async (params) => {
      const res = await http.get('/api/admin/enquiries/export', { params, responseType: 'blob' })
      const name = /filename="?([^";]+)"?/.exec(res.headers['content-disposition'] || '')?.[1] || 'enquiries.csv'
      const url = URL.createObjectURL(res.data)
      const a = Object.assign(document.createElement('a'), { href: url, download: name })
      document.body.appendChild(a)
      a.click()
      a.remove()
      URL.revokeObjectURL(url)
    },
  },
  settings: {
    get: () => api.get('/api/admin/site-settings'),
    update: (body) => api.put('/api/admin/site-settings', body),
  },
  uploadImage: (file, folder = 'content') => {
    const fd = new FormData()
    fd.append('file', file)
    return http.post(`/api/admin/uploads?folder=${folder}`, fd, { timeout: 120000 }).then((r) => r.data.data)
  },
  users: {
    list: () => api.get('/api/admin/users'),
    create: (body) => api.post('/api/admin/users', body),
    update: (id, body) => api.put(`/api/admin/users/${id}`, body),
    resetPassword: (id, newPassword) => api.post(`/api/admin/users/${id}/reset-password`, { newPassword }),
  },
}
