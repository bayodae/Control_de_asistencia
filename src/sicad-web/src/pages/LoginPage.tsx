import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { Icon } from '../components/Icon'

export function LoginPage() {
  const { login, isAuthenticated } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const [usuarioOEmail, setUsuarioOEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')

  if (isAuthenticated) return <Navigate to="/" replace />

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault()
    if (!usuarioOEmail.trim() || !password) {
      setError('Ingresa tu usuario o correo y contraseña.')
      return
    }
    setBusy(true)
    setError('')
    try {
      await login(usuarioOEmail.trim(), password)
      const from = (location.state as { from?: string } | null)?.from ?? '/'
      navigate(from, { replace: true })
    } catch (reason) {
      setError(
        reason instanceof ApiError && (reason.status === 400 || reason.status === 401)
          ? 'Las credenciales ingresadas no son válidas.'
          : reason instanceof Error ? reason.message : 'No se pudo iniciar sesión.',
      )
    } finally { setBusy(false) }
  }

  return (
    <main className="login-page">
      <section className="login-hero" aria-label="Bienvenida">
        <div className="login-hero__content">
          <span className="login-seal" aria-hidden="true">U</span>
          <p className="eyebrow">Universidad Nacional de San Antonio Abad del Cusco</p>
          <h1>Control académico claro, seguro y oportuno.</h1>
          <p>SICAD centraliza horarios y asistencias docentes para una gestión universitaria más eficiente.</p>
          <div className="login-features">
            <span><Icon name="shield" /> Acceso protegido por roles</span>
            <span><Icon name="calendar" /> Seguimiento académico</span>
            <span><Icon name="chart" /> Información para decidir</span>
          </div>
        </div>
      </section>
      <section className="login-panel">
        <div className="login-card">
          <div className="login-card__brand"><span className="brand__seal">U</span><span><strong>SICAD–UNSAAC</strong><small>Sistema de Control de Asistencia Docente</small></span></div>
          <header><h2>Bienvenido</h2><p>Ingresa tus credenciales institucionales.</p></header>
          {error && <div className="form-alert" role="alert"><Icon name="alert" /><span>{error}</span></div>}
          <form onSubmit={handleSubmit} noValidate>
            <div className="form-field form-field--full">
              <label htmlFor="login-user">Usuario o correo institucional</label>
              <input id="login-user" autoComplete="username" autoFocus value={usuarioOEmail} onChange={(event) => setUsuarioOEmail(event.target.value)} placeholder="nombre.apellido o correo@unsaac.edu.pe" disabled={busy} />
            </div>
            <div className="form-field form-field--full">
              <label htmlFor="login-password">Contraseña</label>
              <div className="password-input"><input id="login-password" type={showPassword ? 'text' : 'password'} autoComplete="current-password" value={password} onChange={(event) => setPassword(event.target.value)} placeholder="Ingresa tu contraseña" disabled={busy} /><button type="button" onClick={() => setShowPassword((value) => !value)} aria-label={showPassword ? 'Ocultar contraseña' : 'Mostrar contraseña'}><Icon name={showPassword ? 'eyeOff' : 'eye'} /></button></div>
            </div>
            <button className="button button--primary button--block" type="submit" disabled={busy}>{busy ? <><span className="spinner spinner--small" /> Ingresando…</> : 'Ingresar al sistema'}</button>
          </form>
          <p className="login-help">Si no puedes acceder, contacta al administrador de SICAD.</p>
        </div>
        <footer>© {new Date().getFullYear()} UNSAAC · Uso institucional</footer>
      </section>
    </main>
  )
}
