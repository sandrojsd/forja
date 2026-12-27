import { Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from './auth/AuthContext'
import { ProtectedRoute } from './components/ProtectedRoute'
import { PersonalLayout } from './layouts/PersonalLayout'
import { StudentLayout } from './layouts/StudentLayout'
import { DashboardPage } from './pages/DashboardPage'
import { LoginPage } from './pages/LoginPage'
import { PaymentsPage } from './pages/PaymentsPage'
import { RegisterPage } from './pages/RegisterPage'
import { StudentsPage } from './pages/StudentsPage'
import { StudentHomePage } from './pages/student/StudentHomePage'
import { StudentPlaceholderPage } from './pages/student/StudentPlaceholderPage'

function HomeRedirect() {
  const { user, loading } = useAuth()
  if (loading) return <div className="p-8 text-center text-sm text-muted">Carregando…</div>
  if (!user) return <Navigate to="/login" replace />
  return <Navigate to={user.role === 'Student' ? '/aluno' : '/app'} replace />
}

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/" element={<HomeRedirect />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/cadastro" element={<RegisterPage />} />

        <Route
          path="/app"
          element={
            <ProtectedRoute role="Personal">
              <PersonalLayout />
            </ProtectedRoute>
          }
        >
          <Route index element={<DashboardPage />} />
          <Route path="alunos" element={<StudentsPage />} />
          <Route path="pagamentos" element={<PaymentsPage />} />
        </Route>

        <Route
          path="/aluno"
          element={
            <ProtectedRoute role="Student">
              <StudentLayout />
            </ProtectedRoute>
          }
        >
          <Route index element={<StudentHomePage />} />
          <Route path="mapa" element={<StudentPlaceholderPage title="Mapa muscular" />} />
          <Route path="treino" element={<StudentPlaceholderPage title="Treino de hoje" />} />
          <Route path="historico" element={<StudentPlaceholderPage title="Histórico" />} />
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </AuthProvider>
  )
}
