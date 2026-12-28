import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api } from '../lib/api'
import { branding, DEFAULT_ACCENT } from '../lib/branding'
import type { AuthUser, Student } from '../types'

const STORAGE_KEY = 'forja.auth'

interface AuthState {
  user: AuthUser | null
  studentProfile: Student | null
  loading: boolean
  login: (email: string, password: string) => Promise<void>
  register: (payload: {
    tenantName: string
    slug?: string
    primaryColor: string
    fullName: string
    email: string
    password: string
  }) => Promise<void>
  logout: () => void
  refreshMe: () => Promise<void>
}

const AuthContext = createContext<AuthState | null>(null)

function loadStored(): AuthUser | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY)
    return raw ? (JSON.parse(raw) as AuthUser) : null
  } catch {
    return null
  }
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(() => loadStored())
  const [studentProfile, setStudentProfile] = useState<Student | null>(null)
  const [loading, setLoading] = useState(true)

  const persist = (next: AuthUser | null) => {
    setUser(next)
    if (next) localStorage.setItem(STORAGE_KEY, JSON.stringify(next))
    else localStorage.removeItem(STORAGE_KEY)
  }

  const refreshMe = async () => {
    if (!user?.token) {
      setStudentProfile(null)
      return
    }
    const me = await api.me(user.token)
    const next: AuthUser = {
      ...user,
      fullName: me.fullName,
      email: me.email,
      role: me.role,
      tenantName: me.tenantName,
      tenantSlug: me.tenantSlug,
      brandName: me.brandName,
      primaryColor: me.primaryColor,
      accentColor: me.accentColor,
      logoUrl: me.logoUrl,
      whatsAppNumber: me.whatsAppNumber,
      studentId: me.studentId,
    }
    persist(next)
    setStudentProfile(me.student ?? null)
  }

  useEffect(() => {
    const boot = async () => {
      try {
        if (user?.token) {
          await refreshMe()
        }
      } catch {
        persist(null)
        setStudentProfile(null)
      } finally {
        setLoading(false)
      }
    }
    void boot()
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [])

  useEffect(() => {
    const themeColor = document.querySelector('meta[name="theme-color"]')
    const previousTitle = document.title
    const previousColor = themeColor?.getAttribute('content') ?? DEFAULT_ACCENT
    if (!user) return
    const { accent, brandName } = branding(user)
    document.title = brandName
    themeColor?.setAttribute('content', accent)
    return () => {
      document.title = previousTitle
      themeColor?.setAttribute('content', previousColor)
    }
  }, [user])

  const value = useMemo<AuthState>(
    () => ({
      user,
      studentProfile,
      loading,
      login: async (email, password) => {
        const auth = await api.login(email, password)
        persist(auth)
        if (auth.role === 'Student') {
          const me = await api.me(auth.token)
          setStudentProfile(me.student ?? null)
        } else {
          setStudentProfile(null)
        }
      },
      register: async (payload) => {
        const auth = await api.registerTenant(payload)
        persist(auth)
        setStudentProfile(null)
      },
      logout: () => {
        persist(null)
        setStudentProfile(null)
      },
      refreshMe,
    }),
    [user, studentProfile, loading],
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export function useAuth() {
  const ctx = useContext(AuthContext)
  if (!ctx) throw new Error('useAuth deve ser usado dentro de AuthProvider')
  return ctx
}
