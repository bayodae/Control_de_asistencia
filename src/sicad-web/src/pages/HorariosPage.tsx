import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import type { FormValues, Seccion } from '../types'
import { firstValue, timeWithSeconds, todayInLima } from '../utils/entity'

const dias = [
  { value: 'Lunes', label: 'Lunes' }, { value: 'Martes', label: 'Martes' },
  { value: 'Miercoles', label: 'Miércoles' }, { value: 'Jueves', label: 'Jueves' },
  { value: 'Viernes', label: 'Viernes' }, { value: 'Sabado', label: 'Sábado' },
  { value: 'Domingo', label: 'Domingo' },
]
const tipos = [
  { value: 'Teoria', label: 'Teoría' },
  { value: 'Practica', label: 'Práctica' },
  { value: 'Laboratorio', label: 'Laboratorio' },
]
const displayDay = (value: string) => value === 'Miercoles' ? 'Miércoles' : value === 'Sabado' ? 'Sábado' : value

const config: ResourceConfig<Seccion> = {
  endpoint: endpoints.secciones,
  title: 'Gestión de Horarios Académicos',
  description: 'Programa las sesiones sin cruces de docente, aula o grupo.',
  singular: 'Horario', icon: 'calendar', searchPlaceholder: 'Buscar por docente, curso, grupo o aula…', allowDelete: true,
  exportPath: `${endpoints.secciones}/export`, exportFileName: `horarios-sicad-${todayInLima()}.csv`,
  fields: [
    { name: 'grupoId', label: 'Grupo y curso', type: 'select', required: true, aliases: ['idGrupo'], optionsEndpoint: endpoints.grupos, optionLabel: (item) => `${String(firstValue(item, ['cursoCodigo'], ''))} · ${String(firstValue(item, ['curso']))} — ${String(firstValue(item, ['nombre', 'nombreGrupo']))}` },
    { name: 'docenteId', label: 'Docente', type: 'select', required: true, aliases: ['idDocente'], optionsEndpoint: endpoints.docentes, optionLabel: (item) => `${String(firstValue(item, ['nombreCompleto']))} · ${String(firstValue(item, ['codigo']))}` },
    { name: 'aulaId', label: 'Aula', type: 'select', required: true, aliases: ['idAula'], optionsEndpoint: endpoints.aulas, optionLabel: (item) => `${String(firstValue(item, ['codigo', 'codigoAula']))} · ${String(firstValue(item, ['tipo']))}` },
    { name: 'tipo', label: 'Tipo de sesión', type: 'select', required: true, aliases: ['tipoSeccion'], options: tipos },
    { name: 'dia', label: 'Día', type: 'select', required: true, options: dias },
    { name: 'horaInicio', label: 'Hora de inicio', type: 'time', required: true },
    { name: 'horaFin', label: 'Hora de fin', type: 'time', required: true },
    { name: 'activo', label: 'Horario activo', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Docente', value: (item) => <strong>{String(firstValue(item, ['docente', 'nombreDocente']))}</strong> },
    { label: 'Curso / Grupo', value: (item) => <span>{String(firstValue(item, ['curso', 'nombreCurso']))}<small className="cell-subtitle">{String(firstValue(item, ['grupo', 'nombreGrupo']))}</small></span> },
    { label: 'Aula', keys: ['aula', 'codigoAula'] },
    { label: 'Tipo', keys: ['tipo', 'tipoSeccion'] },
    { label: 'Día', value: (item) => displayDay(String(firstValue(item, ['dia']))) },
    { label: 'Horario', value: (item) => `${String(firstValue(item, ['horaInicio'])).slice(0, 5)} – ${String(firstValue(item, ['horaFin'])).slice(0, 5)}` },
  ],
  filters: [
    { name: 'dia', label: 'Todos los días', options: dias },
    { name: 'tipo', label: 'Todos los tipos', options: tipos },
  ],
  transformPayload: (values: FormValues) => ({
    grupoId: String(values.grupoId), docenteId: String(values.docenteId), aulaId: String(values.aulaId),
    tipo: values.tipo, dia: values.dia, horaInicio: timeWithSeconds(values.horaInicio), horaFin: timeWithSeconds(values.horaFin), activo: Boolean(values.activo),
  }),
  validate: (values) => {
    const errors: Record<string, string> = {}
    if (String(values.horaInicio) >= String(values.horaFin)) {
      errors.horaFin = 'La hora de fin debe ser posterior a la hora de inicio.'
    }
    return errors
  },
}

export function HorariosPage() { return <ResourcePage config={config} /> }
