import { useEffect, useState } from 'react'
import { api } from '../api/client'
import { endpoints } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { ErrorState, LoadingState } from '../components/DataState'
import { Icon } from '../components/Icon'
import { MetricCard } from '../components/MetricCard'
import { PageHeader } from '../components/PageHeader'

interface DashboardStats {
  usuariosActivos: number
  docentesActivos: number
  cursosActivos: number
  seccionesActivas: number
  asistenciasHoy: number
  alertasNoLeidas: number
}

const initialStats: DashboardStats = { usuariosActivos: 0, docentesActivos: 0, cursosActivos: 0, seccionesActivas: 0, asistenciasHoy: 0, alertasNoLeidas: 0 }

export function DashboardPage() {
  const { user } = useAuth()
  const [stats, setStats] = useState(initialStats)
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [reloadKey, setReloadKey] = useState(0)

  useEffect(() => {
    setLoading(true)
    setError('')
    api.get<DashboardStats>(endpoints.dashboard)
      .then(setStats)
      .catch((reason: unknown) => setError(reason instanceof Error ? reason.message : 'No fue posible cargar el panel.'))
      .finally(() => setLoading(false))
  }, [reloadKey])

  const teacherView = user?.rol === 'Docente'

  return (
    <div className="page-stack">
      <PageHeader title={`Buenos días, ${(user?.docente || user?.username || 'usuario').split(' ')[0]}`} description="Este es el resumen operativo del sistema de asistencia docente." />
      {loading ? <LoadingState /> : error ? <ErrorState message={error} onRetry={() => setReloadKey((value) => value + 1)} /> : (
        <>
          <section className="metrics-grid" aria-label="Indicadores principales">
            <MetricCard icon="users" label={teacherView ? 'Mi perfil activo' : 'Docentes activos'} value={stats.docentesActivos} tone="blue" />
            <MetricCard icon="book" label={teacherView ? 'Mis cursos activos' : 'Cursos activos'} value={stats.cursosActivos} tone="purple" />
            <MetricCard icon="calendar" label={teacherView ? 'Mis horarios activos' : 'Horarios activos'} value={stats.seccionesActivas} tone="green" />
            <MetricCard icon="check" label={teacherView ? 'Mis asistencias de hoy' : 'Asistencias de hoy'} value={stats.asistenciasHoy} tone="amber" />
          </section>
          <div className="dashboard-grid">
            <section className="card dashboard-welcome">
              <span className="dashboard-welcome__icon"><Icon name="chart" /></span>
              <div><p className="eyebrow">Gestión académica</p><h2>Todo lo importante, en un mismo lugar</h2><p>Consulta horarios, registra asistencias y atiende alertas con información centralizada y trazable.</p></div>
            </section>
            <section className="card alert-summary">
              <div><span className="metric-card__icon metric-card__icon--red"><Icon name="alert" /></span><span><strong>{stats.alertasNoLeidas}</strong><small>Alertas pendientes</small></span></div>
              <a className="button button--secondary" href="/alertas">Revisar alertas</a>
            </section>
          </div>
        </>
      )}
    </div>
  )
}
