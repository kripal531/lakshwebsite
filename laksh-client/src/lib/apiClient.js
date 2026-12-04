import axios from 'axios'

const TOKEN_KEY = 'laksh_admin_token'

export const tokenStore = {
  get: () => sessionStorage.getItem(TOKEN_KEY),
  set: (t) => sessionStorage.setItem(TOKEN_KEY, t),
  clear: () => sessionStorage.removeItem(TOKEN_KEY),
}

/** Normalised error thrown by every API call. */
export class ApiError extends Error {
  constructor(message, status = 0, errors = null) {
    super(message)
    this.status = status
    this.errors = errors
  }
}

export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '',
  timeout: 30000,
})

http.interceptors.request.use((config) => {
  const token = tokenStore.get()
  if (token && config.url?.startsWith('/api/admin')) config.headers.Authorization = `Bearer ${token}`
  return config
})

let onUnauthorized = null
export const setUnauthorizedHandler = (fn) => { onUnauthorized = fn }

http.interceptors.response.use(
  (res) => res,
  (err) => {
    if (axios.isCancel(err)) return Promise.reject(err)
    const res = err.response
    if (!res) {
      return Promise.reject(new ApiError('Unable to reach the server. Please check your internet connection and try again.', 0))
    }
    const body = res.data && typeof res.data === 'object' ? res.data : {}
    if (res.status === 401 && res.config.url?.startsWith('/api/admin') && !res.config.url.endsWith('/login')) {
      tokenStore.clear()
      onUnauthorized?.()
    }
    const fallback = {
      400: 'The request was invalid.',
      403: 'You do not have permission to do this.',
      404: 'The requested item was not found.',
      413: 'The upload is too large.',
      429: 'Too many requests. Please wait a few minutes and try again.',
    }[res.status] || 'Something went wrong. Please try again.'
    return Promise.reject(new ApiError(body.message || fallback, res.status, body.errors || null))
  },
)

/** Unwraps the { success, data, message } envelope. */
const unwrap = (res) => res.data?.data
export const api = {
  get: (url, params, config) => http.get(url, { params, ...config }).then(unwrap),
  post: (url, body, config) => http.post(url, body, config).then(unwrap),
  put: (url, body) => http.put(url, body).then(unwrap),
  patch: (url, body) => http.patch(url, body).then(unwrap),
  del: (url) => http.delete(url).then(unwrap),
  postWithMessage: (url, body) => http.post(url, body).then((r) => r.data),
}
