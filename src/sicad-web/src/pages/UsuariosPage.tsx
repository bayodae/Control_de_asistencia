import { useState } from 'react'
import { api } from '../api/client'
import { endpoints } from '../api/endpoints'
import { Icon } from '../components/Icon'
import { Modal } from '../components/Modal'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import { ToneBadge } from '../components/StatusBadge'
import { useToast } from '../components/Toast'
import type { FormValues, Usuario } from '../types'
import { entityId, firstValue, formatDateTime, initials } from '../utils/entity'
import { PASSWORD_HELP, strongPasswordError } from '../utils/password'

function ResetPasswordButton({ usuario }: { usuario: Usuario }) {
  const { notify } = useToast()
  const [open, setOpen] = useState(false)
  const [busy, setBusy] = useState(false)
  const [password, setPassword] = useState('')
  const [confirmation, setConfirmation] = useState('')
  const [error, setError] = useState('')
  const close = () => { if (!busy) { setOpen(false); setPassword(''); setConfirmation(''); setError('') } }
  const reset = async (event: React.FormEvent) => {
    event.preventDefault()
    const validation = strongPasswordError(password)
    if (validation) { setError(validation); return }
    if (password !== confirmation) { setError('Las contraseñas no coinciden.'); return }
    setBusy(true)
    try {
      await api.post(`${endpoints.usuarios}/${entityId(usuario)}/reset-password`, { nuevaPassword: password })
      notify('La contraseña fue restablecida correctamente.')
      setOpen(false); setPassword(''); setConfirmation(''); setError('')
    } catch (reason) { notify(reason instanceof Error ? reason.message : 'No se pudo restablecer la contraseña.', 'error') }
    finally { setBusy(false) }
  }
  return <>
    <button className="icon-button icon-button--warning" onClick={() => setOpen(true)} aria-label="Restablecer contraseña" title="Restablecer contraseña"><Icon name="key" /></button>
    <Modal open={open} title="Restablecer contraseña" description={`Define una clave nueva para ${String(firstValue(usuario, ['username', 'email']))}.`} size="small" onClose={close}>
      {error && <div className="form-alert" role="alert"><Icon name="alert" /> {error}</div>}
      <form onSubmit={(event) => void reset(event)}>
        <div className="form-field form-field--full"><label htmlFor={`reset-password-${entityId(usuario)}`}>Contraseña nueva</label><input id={`reset-password-${entityId(usuario)}`} type="password" autoComplete="new-password" value={password} onChange={(event) => { setPassword(event.target.value); setError('') }} disabled={busy} /><small className="field-help">{PASSWORD_HELP}</small></div>
        <div className="form-field form-field--full"><label htmlFor={`reset-confirm-${entityId(usuario)}`}>Confirmar contraseña</label><input id={`reset-confirm-${entityId(usuario)}`} type="password" autoComplete="new-password" value={confirmation} onChange={(event) => { setConfirmation(event.target.value); setError('') }} disabled={busy} /></div>
        <div className="form-actions"><button type="button" className="button button--ghost" onClick={close} disabled={busy}>Cancelar</button><button className="button button--primary" disabled={busy}>{busy ? 'Restableciendo…' : 'Restablecer contraseña'}</button></div>
      </form>
    </Modal>
  </>
}

const roles = ['Administrador', 'Supervisor', 'Docente'].map((value) => ({ value, label: value }))
const config: ResourceConfig<Usuario> = {
  endpoint: endpoints.usuarios, title: 'Gestión de Usuarios', description: 'Administra accesos, perfiles y permisos del sistema.', singular: 'Usuario', icon: 'shield', searchPlaceholder: 'Buscar por usuario, docente o correo…', allowDelete: true,
  fields: [
    { name: 'username', label: 'Nombre de usuario', required: true, minLength: 3, placeholder: 'nombre.apellido' },
    { name: 'email', label: 'Correo institucional', type: 'email', required: true },
    { name: 'password', label: 'Contraseña inicial', type: 'password', required: true, minLength: 12, pattern: /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).+$/, patternMessage: PASSWORD_HELP, createOnly: true },
    { name: 'rol', label: 'Rol', type: 'select', required: true, aliases: ['role'], options: roles },
    { name: 'docenteId', label: 'Docente asociado (opcional)', type: 'select', aliases: ['idDocente'], optionsEndpoint: endpoints.docentes, optionLabel: (item) => `${String(firstValue(item, ['nombreCompleto']))} · ${String(firstValue(item, ['codigo']))}` },
    { name: 'activo', label: 'Usuario activo', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Usuario', value: (item) => { const username = String(firstValue(item, ['username', 'email'])); return <div className="identity-cell"><span className="avatar avatar--small">{initials(username)}</span><span><strong>{username}</strong><small>{String(firstValue(item, ['email']))}</small></span></div> } },
    { label: 'Docente', keys: ['docente', 'nombreDocente'] },
    { label: 'Rol', value: (item) => <ToneBadge value={String(firstValue(item, ['rol', 'role']))} /> },
    { label: 'Último acceso', value: (item) => formatDateTime(firstValue(item, ['ultimoAcceso'], '')) },
  ],
  filters: [{ name: 'rol', label: 'Todos los roles', options: roles }],
  transformPayload: (values: FormValues, editing) => {
    const payload: Record<string, unknown> = { username: values.username, email: values.email, rol: values.rol, docenteId: values.docenteId ? String(values.docenteId) : null, activo: Boolean(values.activo) }
    if (!editing) payload.password = values.password
    return payload
  },
  validate: (values) => {
    const errors: Record<string, string> = {}
    if (values.rol === 'Docente' && !values.docenteId) {
      errors.docenteId = 'Selecciona el docente asociado para un usuario con rol Docente.'
    }
    return errors
  },
  additionalActions: (usuario) => <ResetPasswordButton usuario={usuario} />,
}
export function UsuariosPage() { return <ResourcePage config={config} /> }
