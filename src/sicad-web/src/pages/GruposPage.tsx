import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import type { FormValues, Grupo } from '../types'
import { firstValue } from '../utils/entity'

const config: ResourceConfig<Grupo> = {
  endpoint: endpoints.grupos, title: 'Grupos Académicos', description: 'Organiza los grupos habilitados para cada curso.', singular: 'Grupo', icon: 'users', searchPlaceholder: 'Buscar por grupo o curso…', allowDelete: true,
  fields: [
    { name: 'cursoId', label: 'Curso', type: 'select', required: true, aliases: ['idCurso'], optionsEndpoint: endpoints.cursos, optionLabel: (item) => `${String(firstValue(item, ['codigo', 'codigoCurso']))} · ${String(firstValue(item, ['nombre', 'nombreCurso']))}` },
    { name: 'nombre', label: 'Nombre del grupo', required: true, aliases: ['nombreGrupo'], placeholder: 'Grupo A' },
    { name: 'activo', label: 'Grupo activo', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Grupo', value: (item) => <strong>{String(firstValue(item, ['nombre', 'nombreGrupo']))}</strong> },
    { label: 'Curso', keys: ['curso', 'nombreCurso'] },
    { label: 'Código del curso', value: (item) => <span className="code-pill">{String(firstValue(item, ['cursoCodigo', 'codigoCurso'], '—'))}</span> },
  ],
  transformPayload: (values: FormValues) => ({ cursoId: String(values.cursoId), nombre: values.nombre, activo: Boolean(values.activo) }),
}
export function GruposPage() { return <ResourcePage config={config} /> }
