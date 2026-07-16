import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import type { Curso, FormValues } from '../types'
import { firstValue } from '../utils/entity'

const roman = [
  'I', 'II', 'III', 'IV', 'V', 'VI', 'VII', 'VIII', 'IX', 'X',
  'XI', 'XII', 'XIII', 'XIV', 'XV', 'XVI', 'XVII', 'XVIII', 'XIX', 'XX',
]
const semestres = roman.map((label, index) => ({ value: index + 1, label }))
const config: ResourceConfig<Curso> = {
  endpoint: endpoints.cursos,
  title: 'Catálogo de Cursos',
  description: 'Gestiona las asignaturas de la Escuela Profesional de Ingeniería Informática y de Sistemas.',
  singular: 'Curso', icon: 'book', searchPlaceholder: 'Buscar por código o nombre…', allowDelete: true,
  fields: [
    { name: 'codigo', label: 'Código', required: true, aliases: ['codigoCurso'], placeholder: 'INF-101' },
    { name: 'nombre', label: 'Nombre del curso', required: true, aliases: ['nombreCurso'], fullWidth: true },
    { name: 'semestre', label: 'Semestre', type: 'select', required: true, options: semestres },
    { name: 'creditos', label: 'Créditos', type: 'number', required: true, min: 1, max: 10 },
    { name: 'horas', label: 'Horas semanales', type: 'number', required: true, aliases: ['horasSemanales'], min: 1, max: 20 },
    { name: 'activo', label: 'Curso activo', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Código', value: (item) => <span className="code-pill">{String(firstValue(item, ['codigo', 'codigoCurso']))}</span> },
    { label: 'Curso', value: (item) => <strong>{String(firstValue(item, ['nombre', 'nombreCurso']))}</strong> },
    { label: 'Semestre', value: (item) => <span className="semester-pill">{String(firstValue(item, ['semestre']))}</span> },
    { label: 'Créditos', keys: ['creditos'] },
    { label: 'Horas', value: (item) => `${String(firstValue(item, ['horas', 'horasSemanales']))} h/sem` },
  ],
  filters: [{ name: 'semestre', label: 'Todos los semestres', options: semestres }],
  transformPayload: (values: FormValues) => ({ ...values, semestre: Number(values.semestre), creditos: Number(values.creditos), horas: Number(values.horas), activo: Boolean(values.activo) }),
}
export function CursosPage() { return <ResourcePage config={config} /> }
