import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import { ToneBadge } from '../components/StatusBadge'
import type { Asistencia, FormValues } from '../types'
import { firstValue, formatDateTime, timeWithSeconds, todayInLima } from '../utils/entity'

const estados = ['Presente', 'Ausente', 'Tardanza', 'Justificado'].map((value) => ({ value, label: value }))
const config: ResourceConfig<Asistencia> = {
  endpoint: endpoints.asistencias, title: 'Control de Asistencias', description: 'Registra y consulta la asistencia docente por sesión académica.', singular: 'Asistencia', icon: 'check', searchPlaceholder: 'Buscar por docente, curso o estado…', allowDelete: true, showStatus: false,
  fields: [
    { name: 'horarioId', label: 'Horario académico', type: 'select', required: true, aliases: ['seccionId', 'idSeccion'], optionsEndpoint: endpoints.secciones, optionLabel: (item) => `${String(firstValue(item, ['curso']))} · ${String(firstValue(item, ['docente']))} — ${String(firstValue(item, ['dia']))} ${String(firstValue(item, ['horaInicio'])).slice(0, 5)}` },
    { name: 'fecha', label: 'Fecha', type: 'date', required: true, defaultValue: todayInLima, maxDate: todayInLima },
    { name: 'estado', label: 'Estado', type: 'select', required: true, options: estados },
    { name: 'horaEntrada', label: 'Hora de entrada', type: 'time' },
    { name: 'horaSalida', label: 'Hora de salida', type: 'time' },
    { name: 'observacion', label: 'Observación', type: 'textarea', fullWidth: true, placeholder: 'Detalle opcional del registro' },
  ],
  columns: [
    { label: 'Fecha', value: (item) => formatDateTime(firstValue(item, ['fecha', 'createdAt'])) },
    { label: 'Docente', value: (item) => <strong>{String(firstValue(item, ['docente', 'nombreDocente']))}</strong> },
    { label: 'Curso', keys: ['curso', 'nombreCurso'] },
    { label: 'Estado', value: (item) => <ToneBadge value={String(firstValue(item, ['estado']))} /> },
    { label: 'Horario registrado', value: (item) => `${String(firstValue(item, ['horaEntrada'], '—')).slice(0, 5)} – ${String(firstValue(item, ['horaSalida'], '—')).slice(0, 5)}` },
    { label: 'Origen', keys: ['origen'] },
    { label: 'Registrado por', keys: ['registradoPor'] },
    { label: 'Observación', keys: ['observacion'] },
  ],
  filters: [{ name: 'estado', label: 'Todos los estados', options: estados }],
  permissions: {
    create: ['Administrador', 'Supervisor', 'Docente'],
    edit: ['Administrador', 'Supervisor', 'Docente'],
    delete: ['Administrador', 'Supervisor', 'Docente'],
  },
  validate: (values) => {
    const errors: Record<string, string> = {}
    if (String(values.fecha) > todayInLima()) {
      errors.fecha = 'La fecha de asistencia no puede ser futura.'
    }
    if (values.horaSalida && !values.horaEntrada) {
      errors.horaEntrada = 'La hora de entrada es obligatoria cuando registras una salida.'
    }
    if (values.horaEntrada && values.horaSalida && String(values.horaEntrada) > String(values.horaSalida)) {
      errors.horaSalida = 'La hora de salida no puede ser anterior a la entrada.'
    }
    return errors
  },
  transformPayload: (values: FormValues) => ({ horarioId: String(values.horarioId), fecha: values.fecha, estado: values.estado, horaEntrada: timeWithSeconds(values.horaEntrada), horaSalida: timeWithSeconds(values.horaSalida), origen: 'Manual', observacion: values.observacion || null }),
}
export function AsistenciasPage() { return <ResourcePage config={config} /> }
