import { api } from '../api/client'
import { endpoints } from '../api/endpoints'
import { Icon } from '../components/Icon'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import { ToneBadge } from '../components/StatusBadge'
import { useToast } from '../components/Toast'
import type { Alerta, FormValues } from '../types'
import { entityId, firstValue, formatDateTime } from '../utils/entity'
import { useAuth } from '../auth/AuthContext'

function MarkReadButton({ alerta, reload }: { alerta: Alerta; reload: () => void }) {
  const { notify } = useToast()
  const { user } = useAuth()
  const read = firstValue(alerta, ['leida'], false) === true
  const assignedUserId = String(firstValue(alerta, ['usuarioId'], ''))
  if (read || (user?.rol === 'Docente' && !assignedUserId)) return null
  return <button className="icon-button icon-button--success" title="Marcar como leída" aria-label="Marcar alerta como leída" onClick={async () => {
    try { await api.patch(`${endpoints.alertas}/${entityId(alerta)}/leida`, { leida: true }); notify('Alerta marcada como leída.'); reload() }
    catch (reason) { notify(reason instanceof Error ? reason.message : 'No se pudo actualizar la alerta.', 'error') }
  }}><Icon name="check" /></button>
}

const niveles = [
  { value: 'Informativa', label: 'Informativa' },
  { value: 'Advertencia', label: 'Advertencia' },
  { value: 'Critica', label: 'Crítica' },
]
const tipos = ['Inasistencia', 'Tardanza', 'Horario', 'Sistema', 'Informativa'].map((value) => ({ value, label: value }))
const config: ResourceConfig<Alerta> = {
  endpoint: endpoints.alertas, title: 'Alertas y Notificaciones', description: 'Atiende incidencias académicas y comunicaciones del sistema.', singular: 'Alerta', icon: 'alert', searchPlaceholder: 'Buscar por tipo, usuario o mensaje…', allowDelete: true, showStatus: false,
  fields: [
    {
      name: 'usuarioId', label: 'Usuario destinatario (opcional)', type: 'select', optionsEndpoint: endpoints.usuariosOpciones,
      optionLabel: (item) => `${String(firstValue(item, ['username']))}${firstValue(item, ['docente'], '') ? ` · ${String(firstValue(item, ['docente']))}` : ''}`,
      selectedOption: (item) => {
        const value = String(firstValue(item, ['usuarioId'], ''))
        const label = String(firstValue(item, ['usuario', 'username'], 'Usuario actual'))
        return value ? { value, label: `${label} · destinatario actual` } : null
      },
    },
    { name: 'tipo', label: 'Tipo de alerta', type: 'select', required: true, options: tipos },
    { name: 'nivel', label: 'Nivel', type: 'select', required: true, aliases: ['severidad'], options: niveles },
    { name: 'mensaje', label: 'Mensaje', type: 'textarea', required: true, fullWidth: true, minLength: 5 },
  ],
  columns: [
    { label: 'Tipo', value: (item) => <ToneBadge value={String(firstValue(item, ['tipo']))} /> },
    { label: 'Nivel', value: (item) => <ToneBadge value={String(firstValue(item, ['nivel', 'severidad']))} /> },
    { label: 'Mensaje', keys: ['mensaje'] },
    { label: 'Destinatario', keys: ['usuario', 'username'] },
    { label: 'Fecha', value: (item) => formatDateTime(firstValue(item, ['createdAt', 'fecha'])) },
    { label: 'Lectura', value: (item) => firstValue(item, ['leida'], false) === true ? <span className="badge badge--muted">Leída</span> : <span className="badge badge--danger">Pendiente</span> },
  ],
  filters: [{ name: 'nivel', label: 'Todos los niveles', options: niveles }, { name: 'leida', label: 'Todas las lecturas', options: [{ value: false, label: 'Pendientes' }, { value: true, label: 'Leídas' }] }],
  transformPayload: (values: FormValues) => ({ usuarioId: values.usuarioId ? String(values.usuarioId) : null, tipo: values.tipo, nivel: values.nivel, mensaje: values.mensaje }),
  additionalActions: (alerta, reload) => <MarkReadButton alerta={alerta} reload={reload} />,
  permissions: { extra: ['Administrador', 'Supervisor', 'Docente'] },
}
export function AlertasPage() { return <ResourcePage config={config} /> }
