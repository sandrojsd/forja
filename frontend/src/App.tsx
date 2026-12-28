import { Navigate, Route, Routes } from 'react-router-dom'
import { AuthProvider, useAuth } from './auth/AuthContext'
import { ProtectedRoute } from './components/ProtectedRoute'
import { PersonalLayout } from './layouts/PersonalLayout'
import { StudentLayout } from './layouts/StudentLayout'
import { DashboardPage } from './pages/DashboardPage'
import { ExercisesPage } from './pages/ExercisesPage'
import { ExerciseVideosPage } from './pages/ExerciseVideosPage'
import { LoginPage } from './pages/LoginPage'
import { PaymentsPage } from './pages/PaymentsPage'
import { RegisterPage } from './pages/RegisterPage'
import { SettingsPage } from './pages/SettingsPage'
import { StudentsPage } from './pages/StudentsPage'
import { WorkoutsPage } from './pages/WorkoutsPage'
import { HistoryPage } from './pages/student/HistoryPage'
import { MuscleMapPage } from './pages/student/MuscleMapPage'
import { StudentHomePage } from './pages/student/StudentHomePage'
import { TodayWorkoutPage } from './pages/student/TodayWorkoutPage'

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
          <Route path="exercicios" element={<ExercisesPage />} />
          <Route path="videos" element={<ExerciseVideosPage />} />
          <Route path="treinos" element={<WorkoutsPage />} />
          <Route path="configuracoes" element={<SettingsPage />} />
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
          <Route path="mapa" element={<MuscleMapPage />} />
          <Route path="treino" element={<TodayWorkoutPage />} />
          <Route path="historico" element={<HistoryPage />} />
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </AuthProvider>
  )
}
