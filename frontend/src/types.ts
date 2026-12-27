export type UserRole = 'Personal' | 'Student'

export type PaymentStatus = 'Pendente' | 'Pago' | 'Atrasado'
export type PaymentMethod = 'Pix' | 'Cartao' | 'Dinheiro' | 'Transferencia'

export interface AuthUser {
  token: string
  userId: string
  fullName: string
  email: string
  role: UserRole
  tenantId: string
  tenantName: string
  tenantSlug: string
  primaryColor: string
  logoUrl?: string | null
  studentId?: string | null
}

export interface Student {
  id: string
  fullName: string
  email?: string | null
  whatsApp: string
  birthDate: string
  goal?: string | null
  healthNotes?: string | null
  planName: string
  monthlyFee: number
  paymentDueDay: number
  isActive: boolean
  hasPortalAccess: boolean
  createdAt: string
}

export interface Payment {
  id: string
  studentId: string
  studentName: string
  studentWhatsApp: string
  competenceYear: number
  competenceMonth: number
  amount: number
  dueDate: string
  paidAt?: string | null
  paymentMethod?: PaymentMethod | null
  status: PaymentStatus
  notes?: string | null
  whatsAppReminderUrl: string
}

export interface DashboardSummary {
  activeStudents: number
  recebido: number
  aReceber: number
  atrasado: number
  birthdaysToday: number
  birthdaysNext7Days: number
  birthdaysThisMonth: number
}

export interface BirthdayStudent {
  id: string
  fullName: string
  whatsApp: string
  birthDate: string
  daysUntil: number
  whatsAppUrl: string
}

export interface BirthdaysResponse {
  today: BirthdayStudent[]
  next7Days: BirthdayStudent[]
  thisMonth: BirthdayStudent[]
}

export interface PaymentSummary {
  total: number
  recebido: number
  aReceber: number
  atrasado: number
  count: number
}
