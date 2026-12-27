import type {
  AuthUser,
  BirthdaysResponse,
  BodySide,
  DashboardSummary,
  Exercise,
  Payment,
  PaymentMethod,
  PaymentStatus,
  PaymentSummary,
  Student,
  UpsertExercisePayload,
  UpsertWorkoutPlanPayload,
  VideoStatus,
  WorkoutHistory,
  WorkoutPlan,
  WorkoutPlanSummary,
  WorkoutSetLog,
  SetDifficulty,
  ExerciseProgressDetail,
  StudentProgress,
  TenantSettings,
  UpdateTenantSettingsPayload,
} from '../types'

const API_BASE = import.meta.env.VITE_API_URL ?? ''

type ApiError = { message?: string }

async function request<T>(path: string, options: RequestInit = {}, token?: string | null): Promise<T> {
  const headers = new Headers(options.headers)
  if (!(options.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json')
  }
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

export function mediaUrl(path?: string | null): string | undefined {
  if (!path) return undefined
  if (path.startsWith('http://') || path.startsWith('https://')) return path
  return `${API_BASE}${path}`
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

  listExercises: (
    token: string,
    opts?: { muscleGroup?: string; bodySide?: BodySide | ''; search?: string; videoStatus?: VideoStatus | '' },
  ) => {
    const params = new URLSearchParams()
    if (opts?.muscleGroup) params.set('muscleGroup', opts.muscleGroup)
    if (opts?.bodySide) params.set('bodySide', opts.bodySide)
    if (opts?.search) params.set('search', opts.search)
    if (opts?.videoStatus) params.set('videoStatus', opts.videoStatus)
    const qs = params.toString()
    return request<Exercise[]>(`/api/exercises${qs ? `?${qs}` : ''}`, {}, token)
  },

  getExercise: (token: string, id: string) => request<Exercise>(`/api/exercises/${id}`, {}, token),

  createExercise: (token: string, payload: UpsertExercisePayload) =>
    request<Exercise>('/api/exercises', { method: 'POST', body: JSON.stringify(payload) }, token),

  updateExercise: (token: string, id: string, payload: UpsertExercisePayload) =>
    request<Exercise>(`/api/exercises/${id}`, { method: 'PUT', body: JSON.stringify(payload) }, token),

  updateExerciseVideo: (
    token: string,
    id: string,
    payload: { videoUrl?: string | null; videoStatus: VideoStatus; thumbnailUrl?: string | null },
  ) => request<Exercise>(`/api/exercises/${id}/video`, { method: 'PUT', body: JSON.stringify(payload) }, token),

  uploadExerciseVideo: (token: string, id: string, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return request<Exercise>(`/api/exercises/${id}/upload-video`, { method: 'POST', body: form }, token)
  },

  deleteExercise: (token: string, id: string) =>
    request<void>(`/api/exercises/${id}`, { method: 'DELETE' }, token),

  listWorkoutPlans: (token: string, studentId?: string) => {
    const params = new URLSearchParams()
    if (studentId) params.set('studentId', studentId)
    const qs = params.toString()
    return request<WorkoutPlanSummary[]>(`/api/workouts/plans${qs ? `?${qs}` : ''}`, {}, token)
  },

  getWorkoutPlan: (token: string, id: string) =>
    request<WorkoutPlan>(`/api/workouts/plans/${id}`, {}, token),

  createWorkoutPlan: (token: string, payload: UpsertWorkoutPlanPayload) =>
    request<WorkoutPlan>('/api/workouts/plans', { method: 'POST', body: JSON.stringify(payload) }, token),

  updateWorkoutPlan: (token: string, id: string, payload: UpsertWorkoutPlanPayload) =>
    request<WorkoutPlan>(`/api/workouts/plans/${id}`, { method: 'PUT', body: JSON.stringify(payload) }, token),

  deleteWorkoutPlan: (token: string, id: string) =>
    request<void>(`/api/workouts/plans/${id}`, { method: 'DELETE' }, token),

  myActiveWorkout: (token: string) => request<WorkoutPlan>('/api/workouts/me/active', {}, token),

  myWorkoutHistory: (token: string) => request<WorkoutHistory>('/api/workouts/me/history', {}, token),

  logMySet: (
    token: string,
    payload: { exerciseId: string; workoutExerciseId?: string | null; reps: number; weightKg: number; difficulty: SetDifficulty },
  ) => request<WorkoutSetLog>('/api/workouts/me/sets', { method: 'POST', body: JSON.stringify(payload) }, token),

  studentExerciseProgress: (token: string, exerciseId: string) =>
    request<ExerciseProgressDetail>(`/api/student/exercises/${exerciseId}/progress`, {}, token),

  studentProgress: (token: string, studentId: string) =>
    request<StudentProgress>(`/api/students/${studentId}/progress`, {}, token),

  getTenantSettings: (token: string) => request<TenantSettings>('/api/tenant/settings', {}, token),

  updateTenantSettings: (token: string, payload: UpdateTenantSettingsPayload) =>
    request<TenantSettings>('/api/tenant/settings', { method: 'PUT', body: JSON.stringify(payload) }, token),

  uploadTenantLogo: (token: string, file: File) => {
    const form = new FormData()
    form.append('file', file)
    return request<TenantSettings>('/api/tenant/logo', { method: 'POST', body: form }, token)
  },
}
