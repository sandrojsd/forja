export type UserRole = 'Personal' | 'Student'

export type PaymentStatus = 'Pendente' | 'Pago' | 'Atrasado'
export type PaymentMethod = 'Pix' | 'Cartao' | 'Dinheiro' | 'Transferencia'

export type BodySide = 'Front' | 'Back'
export type VideoStatus = 'Pending' | 'InReview' | 'Approved'
export type SetDifficulty = 'Facil' | 'Moderado' | 'Dificil' | 'Falha'

export const MUSCLE_GROUPS = [
  'Ombros',
  'Peito',
  'Bíceps',
  'Antebraços',
  'Abdômen',
  'Quadríceps',
  'Panturrilhas',
  'Costas',
  'Tríceps',
  'Glúteos',
  'Posterior de Coxa',
] as const

export type MuscleGroup = (typeof MUSCLE_GROUPS)[number]

export const SUB_MUSCLES: Record<string, string[]> = {
  Ombros: ['Deltoide anterior', 'Deltoide lateral', 'Deltoide posterior'],
  Peito: ['Peitoral superior', 'Peitoral médio', 'Peitoral inferior'],
  Bíceps: ['Cabeça longa', 'Cabeça curta'],
  Antebraços: ['Flexores', 'Extensores'],
  Abdômen: ['Reto abdominal', 'Oblíquos', 'Transverso'],
  Quadríceps: ['Reto femoral', 'Vasto lateral', 'Vasto medial'],
  Panturrilhas: ['Gastrocnêmio', 'Sóleo'],
  Costas: ['Grande dorsal', 'Romboides', 'Trapézio médio', 'Eretores da espinha'],
  Tríceps: ['Cabeça longa', 'Cabeça lateral', 'Cabeça medial'],
  Glúteos: ['Glúteo máximo', 'Glúteo médio'],
  'Posterior de Coxa': ['Bíceps femoral', 'Semitendíneo', 'Semimembranáceo'],
}

export interface AuthUser {
  token: string
  userId: string
  fullName: string
  email: string
  role: UserRole
  tenantId: string
  tenantName: string
  tenantSlug: string
  brandName: string
  primaryColor: string
  accentColor: string
  logoUrl?: string | null
  whatsAppNumber?: string | null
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

export interface Exercise {
  id: string
  tenantId?: string | null
  isGlobal: boolean
  name: string
  muscleGroup: string
  subMuscle?: string | null
  bodySide: BodySide
  instructions?: string | null
  tips?: string | null
  defaultLoadHint?: string | null
  videoUrl?: string | null
  videoStatus: VideoStatus
  thumbnailUrl?: string | null
  createdAt: string
}

export interface WorkoutExercise {
  id: string
  exerciseId: string
  exerciseName: string
  muscleGroup: string
  subMuscle?: string | null
  bodySide: BodySide
  instructions?: string | null
  tips?: string | null
  videoUrl?: string | null
  videoStatus: VideoStatus
  thumbnailUrl?: string | null
  order: number
  sets: number
  reps: string
  loadHint?: string | null
  restSeconds?: number | null
  notes?: string | null
}

export interface WorkoutDay {
  id: string
  name: string
  order: number
  dayOfWeek?: number | null
  exercises: WorkoutExercise[]
}

export interface WorkoutPlan {
  id: string
  studentId: string
  studentName: string
  title: string
  description?: string | null
  isActive: boolean
  createdAt: string
  days: WorkoutDay[]
}

export interface WorkoutPlanSummary {
  id: string
  studentId: string
  studentName: string
  title: string
  description?: string | null
  isActive: boolean
  createdAt: string
  dayCount: number
  exerciseCount: number
}

export interface WorkoutSetLog {
  id: string
  exerciseId: string
  exerciseName: string
  muscleGroup: string
  workoutExerciseId?: string | null
  reps: number
  weightKg: number
  difficulty: SetDifficulty
  performedAt: string
}

export interface ExerciseProgress {
  exerciseId: string
  exerciseName: string
  muscleGroup: string
  totalSets: number
  lastWeightKg?: number | null
  maxWeightKg?: number | null
  lastPerformedAt?: string | null
}

export interface WorkoutHistory {
  logs: WorkoutSetLog[]
  progress: ExerciseProgress[]
}

export interface ExerciseSessionProgress {
  date: string
  bestWeightKg: number
  totalVolumeKg: number
  totalSets: number
  estimated1RmKg: number
}

export interface ExerciseProgressDetail {
  exerciseId: string
  exerciseName: string
  muscleGroup: string
  bestWeightKg?: number | null
  bestEstimated1RmKg?: number | null
  sessions: ExerciseSessionProgress[]
}

export interface TopProgressedExercise {
  exerciseId: string
  exerciseName: string
  muscleGroup: string
  latestWeightKg: number
  bestWeightKg: number
  totalSets: number
  recentSessions: ExerciseSessionProgress[]
}

export interface StudentProgress {
  studentId: string
  studentName: string
  sessionsLast7Days: number
  sessionsLast30Days: number
  lastWorkoutAt?: string | null
  totalSets: number
  topProgressedExercises: TopProgressedExercise[]
}

export interface UpdateTenantSettingsPayload {
  brandName: string
  accentColor: string
  whatsAppNumber?: string | null
  defaultMonthlyFee?: number | null
  timeZoneId: string
}

export interface TenantSettings extends UpdateTenantSettingsPayload {
  name: string
  slug: string
  logoUrl?: string | null
  availableTimeZones: { id: string; label: string }[]
}

export interface UpsertExercisePayload {
  name: string
  muscleGroup: string
  subMuscle?: string | null
  bodySide: BodySide
  instructions?: string | null
  tips?: string | null
  defaultLoadHint?: string | null
  videoUrl?: string | null
  videoStatus?: VideoStatus | null
  thumbnailUrl?: string | null
}

export interface UpsertWorkoutPlanPayload {
  studentId: string
  title: string
  description?: string | null
  isActive: boolean
  days: {
    name: string
    order: number
    dayOfWeek?: number | null
    exercises: {
      exerciseId: string
      order: number
      sets: number
      reps: string
      loadHint?: string | null
      restSeconds?: number | null
      notes?: string | null
    }[]
  }[]
}
