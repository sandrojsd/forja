import type {
  AuthUser,
  BirthdaysResponse,
  DashboardSummary,
  Payment,
  PaymentMethod,
  PaymentStatus,
  PaymentSummary,
  Student,
} from '../types'

const API_BASE = import.meta.env.VITE_API_URL ?? ''

type ApiError = { message?: string }

async function request<T>(path: string, options: RequestInit = {}, token?: string | null): Promise<T> {
  const headers = new Headers(options.headers)
  headers.set('Content-Type', 'application/json')
  if (token) {
    headers.set('Authorization', `Bearer ${token}`)
  }

  const response = await fetch(`${API_BASE}${path}`, { ...options, headers })
  if (!response.ok) {
    let message = 'Falha na requisição'
    try {
      const data = (await response.json()) as ApiError
      if (data.message) message = data.message
    } catch {
      /* ignore */
    }
    throw new Error(message)
  }

  if (response.status === 204) {
    return undefined as T
  }

  return (await response.json()) as T
}

export const api = {
  login: (email: string, password: string) =>
    request<AuthUser>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify({ email, password }),
    }),

  registerTenant: (payload: {
    tenantName: string
    slug?: string
    primaryColor: string
    fullName: string
    email: string
    password: string
  }) =>
    request<AuthUser>('/api/auth/register-tenant', {
      method: 'POST',
      body: JSON.stringify(payload),
    }),

  me: (token: string) => request<AuthUser & { student?: Student | null }>('/api/auth/me', {}, token),

  dashboardSummary: (token: string) => request<DashboardSummary>('/api/dashboard/summary', {}, token),

  birthdays: (token: string) => request<BirthdaysResponse>('/api/dashboard/birthdays', {}, token),

  listStudents: (token: string, search?: string, isActive?: boolean | null) => {
    const params = new URLSearchParams()
    if (search) params.set('search', search)
    if (isActive !== null && isActive !== undefined) params.set('isActive', String(isActive))
    const qs = params.toString()
    return request<Student[]>(`/api/students${qs ? `?${qs}` : ''}`, {}, token)
  },

  createStudent: (token: string, payload: Partial<Student> & { fullName: string; whatsApp: string; birthDate: string; planName: string; monthlyFee: number; paymentDueDay: number }) =>
    request<Student>('/api/students', { method: 'POST', body: JSON.stringify(payload) }, token),

  updateStudent: (token: string, id: string, payload: object) =>
    request<Student>(`/api/students/${id}`, { method: 'PUT', body: JSON.stringify(payload) }, token),

  deactivateStudent: (token: string, id: string) =>
    request<void>(`/api/students/${id}/deactivate`, { method: 'POST' }, token),

  provisionLogin: (token: string, id: string, email: string, password: string) =>
    request<{ studentId: string; email: string; message: string }>(
      `/api/students/${id}/portal-login`,
      { method: 'POST', body: JSON.stringify({ email, password }) },
      token,
    ),

  listPayments: (token: string, year: number, month: number, status?: PaymentStatus | '') => {
    const params = new URLSearchParams({ year: String(year), month: String(month) })
    if (status) params.set('status', status)
    return request<Payment[]>(`/api/payments?${params}`, {}, token)
  },

  paymentSummary: (token: string, year: number, month: number) =>
    request<PaymentSummary>(`/api/payments/summary?year=${year}&month=${month}`, {}, token),

  generatePayments: (token: string, year: number, month: number) =>
    request<{ created: number; skipped: number; year: number; month: number }>(
      '/api/payments/generate',
      { method: 'POST', body: JSON.stringify({ year, month }) },
      token,
    ),

  markPaid: (token: string, id: string, paymentMethod: PaymentMethod, notes?: string) =>
    request<Payment>(
      `/api/payments/${id}/mark-paid`,
      { method: 'POST', body: JSON.stringify({ paymentMethod, notes }) },
      token,
    ),
}
