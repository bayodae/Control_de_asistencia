import { useState } from 'react'
import { api } from '../api/client'
import { endpoints } from '../api/endpoints'
import { useAuth } from '../auth/AuthContext'
import { Icon } from '../components/Icon'
import { PageHeader } from '../components/PageHeader'
import { useToast } from '../components/Toast'
import { initials } from '../utils/entity'
import { PASSWORD_HELP, strongPasswordError } from '../utils/password'
import { useNavigate } from 'react-router-dom'

export function AccountPage() {
  const { user, logout } = useAuth()
  const navigate = useNavigate()
  const { notify } = useToast()
  const [actual, setActual] = useState('')
  const [nueva, setNueva] = useState('')
  const [confirmacion, setConfirmacion] = useState('')
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const displayName = user?.docente || user?.username || 'Usuario SICAD'

  const submit = async (event: React.FormEvent) => {
    event.preventDefault()
    if (!actual) { setError('Ingresa tu contraseña actual.'); return }
    const validation = strongPasswordError(nueva)
    if (validation) { setError(validation); return }
    if (nueva !== confirmacion) { setError('La confirmación no coincide con la contraseña nueva.'); return }
    setBusy(true); setError('')
    try {
      await api.post(endpoints.auth.cambiarClave, { passwordActual: actual, passwordNueva: nueva })
      notify('Tu contraseña se actualizó. Inicia sesión nuevamente.')
      logout()
      navigate('/login', { replace: true })
    } catch (reason) { setError(reason instanceof Error ? reason.message : 'No se pudo cambiar la contraseña.') }
    finally { setBusy(false) }
  }

  return <div className="page-stack">
    <PageHeader title="Mi cuenta" description="Consulta tu perfil y mantén segura tu contraseña." />
    <div className="account-grid">
      <section className="card profile-card"><span className="profile-card__avatar">{initials(displayName)}</span><h2>{displayName}</h2><p>{user?.email}</p><span className="badge badge--danger">{user?.rol}</span></section>
      <section className="card account-form"><div className="section-heading"><span className="metric-card__icon metric-card__icon--red"><Icon name="key" /></span><div><h2>Cambiar contraseña</h2><p>{PASSWORD_HELP}</p></div></div>
        {error && <div className="form-alert" role="alert"><Icon name="alert" /> {error}</div>}
        <form onSubmit={submit}>
          <div className="form-field form-field--full"><label htmlFor="current-password">Contraseña actual</label><input id="current-password" type="password" autoComplete="current-password" value={actual} onChange={(event) => setActual(event.target.value)} /></div>
          <div className="form-field form-field--full"><label htmlFor="new-password">Contraseña nueva</label><input id="new-password" type="password" autoComplete="new-password" value={nueva} onChange={(event) => setNueva(event.target.value)} /></div>
          <div className="form-field form-field--full"><label htmlFor="confirm-password">Confirmar contraseña nueva</label><input id="confirm-password" type="password" autoComplete="new-password" value={confirmacion} onChange={(event) => setConfirmacion(event.target.value)} /></div>
          <div className="form-actions"><button className="button button--primary" disabled={busy}>{busy ? 'Actualizando…' : 'Actualizar contraseña'}</button></div>
        </form>
      </section>
    </div>
  </div>
}
