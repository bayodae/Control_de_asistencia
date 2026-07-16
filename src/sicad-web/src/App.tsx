import { BrowserRouter, Route, Routes } from 'react-router-dom'
import { ProtectedRoute } from './auth/ProtectedRoute'
import { AppShell } from './components/AppShell'
import { AccountPage } from './pages/AccountPage'
import { AlertasPage } from './pages/AlertasPage'
import { AsistenciasPage } from './pages/AsistenciasPage'
import { AulasPage } from './pages/AulasPage'
import { CursosPage } from './pages/CursosPage'
import { DashboardPage } from './pages/DashboardPage'
import { DocentesPage } from './pages/DocentesPage'
import { GruposPage } from './pages/GruposPage'
import { HorariosPage } from './pages/HorariosPage'
import { LoginPage } from './pages/LoginPage'
import { ReportsPage } from './pages/ReportsPage'
import { ForbiddenPage, NotFoundPage } from './pages/StatePages'
import { UsuariosPage } from './pages/UsuariosPage'

export function App() {
  return <BrowserRouter><Routes>
    <Route path="/login" element={<LoginPage />} />
    <Route element={<ProtectedRoute />}>
      <Route element={<AppShell />}>
        <Route index element={<DashboardPage />} />
        <Route path="horarios" element={<HorariosPage />} />
        <Route path="asistencias" element={<AsistenciasPage />} />
        <Route path="alertas" element={<AlertasPage />} />
        <Route path="cursos" element={<CursosPage />} />
        <Route path="aulas" element={<AulasPage />} />
        <Route path="grupos" element={<GruposPage />} />
        <Route path="mi-cuenta" element={<AccountPage />} />
        <Route path="sin-permiso" element={<ForbiddenPage />} />
        <Route element={<ProtectedRoute roles={['Administrador', 'Supervisor']} />}>
          <Route path="docentes" element={<DocentesPage />} />
          <Route path="reportes" element={<ReportsPage />} />
        </Route>
        <Route element={<ProtectedRoute roles={['Administrador']} />}>
          <Route path="usuarios" element={<UsuariosPage />} />
        </Route>
      </Route>
    </Route>
    <Route path="*" element={<NotFoundPage />} />
  </Routes></BrowserRouter>
}
