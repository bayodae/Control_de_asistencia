import { useEffect, useState } from 'react'
import { NavLink, Outlet, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/AuthContext'
import type { IconName } from './Icon'
import { Icon } from './Icon'
import type { Role } from '../types'
import { initials } from '../utils/entity'

interface MenuItem {
  label: string
  to: string
  icon: IconName
  roles: Role[]
}

const allRoles: Role[] = ['Administrador', 'Supervisor', 'Docente']
const managementRoles: Role[] = ['Administrador', 'Supervisor']
const menuItems: MenuItem[] = [
  { label: 'Dashboard', to: '/', icon: 'dashboard', roles: allRoles },
  { label: 'Docentes', to: '/docentes', icon: 'users', roles: managementRoles },
  { label: 'Cursos', to: '/cursos', icon: 'book', roles: allRoles },
  { label: 'Aulas', to: '/aulas', icon: 'building', roles: allRoles },
  { label: 'Grupos', to: '/grupos', icon: 'users', roles: allRoles },
  { label: 'Horarios', to: '/horarios', icon: 'calendar', roles: allRoles },
  { label: 'Asistencias', to: '/asistencias', icon: 'check', roles: allRoles },
  { label: 'Alertas', to: '/alertas', icon: 'alert', roles: allRoles },
  { label: 'Reportes', to: '/reportes', icon: 'chart', roles: managementRoles },
  { label: 'Usuarios', to: '/usuarios', icon: 'shield', roles: ['Administrador'] },
]

export function AppShell() {
  const { user, logout } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [isMobile, setIsMobile] = useState(() => window.matchMedia('(max-width: 860px)').matches)
  const location = useLocation()

  useEffect(() => setMobileOpen(false), [location.pathname])
  useEffect(() => {
    const media = window.matchMedia('(max-width: 860px)')
    const handleChange = (event: MediaQueryListEvent) => {
      setIsMobile(event.matches)
      if (!event.matches) setMobileOpen(false)
    }
    setIsMobile(media.matches)
    media.addEventListener('change', handleChange)
    return () => media.removeEventListener('change', handleChange)
  }, [])
  const currentItem = menuItems.find((item) =>
    item.to === '/' ? location.pathname === '/' : location.pathname.startsWith(item.to),
  )
  const displayName = user?.docente || user?.username || 'Usuario SICAD'
  const sidebarHidden = isMobile && !mobileOpen

  return (
    <div className="app-shell">
      <a className="skip-link" href="#main-content">Saltar al contenido principal</a>
      {isMobile && mobileOpen && <button className="sidebar-scrim" aria-label="Cerrar menú" onClick={() => setMobileOpen(false)} />}
      <aside id="primary-sidebar" className={`sidebar${mobileOpen ? ' sidebar--open' : ''}`} aria-label="Navegación principal" aria-hidden={sidebarHidden} inert={sidebarHidden}>
        <div className="brand">
          <span className="brand__seal" aria-hidden="true">U</span>
          <span><strong>SICAD–UNSAAC</strong><small>Control de Asistencia Docente</small></span>
        </div>
        <nav className="sidebar__nav">
          {menuItems.filter((item) => user && item.roles.includes(user.rol)).map((item) => (
            <NavLink key={item.to} to={item.to} end={item.to === '/'}>
              <Icon name={item.icon} />
              <span>{item.label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="sidebar__footer">
          <div className="sidebar-user">
            <span className="avatar">{initials(displayName)}</span>
            <span><strong>{displayName}</strong><small>{user?.rol}</small></span>
          </div>
          <NavLink className="sidebar-account" to="/mi-cuenta"><Icon name="key" /> Mi cuenta</NavLink>
          <button className="sidebar-logout" onClick={logout}><Icon name="logout" /> Cerrar sesión</button>
        </div>
      </aside>

      <div className="app-shell__body">
        <header className="topbar">
          <button className="icon-button topbar__menu" onClick={() => setMobileOpen(true)} aria-label="Abrir menú" aria-controls="primary-sidebar" aria-expanded={mobileOpen}><Icon name="menu" /></button>
          <div className="breadcrumbs" aria-label="Migas de pan">
            <span>Inicio</span><span aria-hidden="true">/</span><strong>{currentItem?.label ?? 'SICAD'}</strong>
          </div>
          <div className="topbar__profile">
            <span><strong>{displayName}</strong><small>{user?.rol}</small></span>
            <span className="avatar">{initials(displayName)}</span>
          </div>
        </header>
        <main id="main-content" className="main-content" tabIndex={-1}><Outlet /></main>
      </div>
    </div>
  )
}
