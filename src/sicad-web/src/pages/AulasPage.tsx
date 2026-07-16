import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import type { Aula, FormValues } from '../types'
import { firstValue } from '../utils/entity'

const tipos = ['Aula', 'Laboratorio', 'Auditorio', 'Taller'].map((value) => ({ value, label: value }))
const config: ResourceConfig<Aula> = {
  endpoint: endpoints.aulas, title: 'Gestión de Aulas', description: 'Administra los espacios disponibles para las actividades académicas.', singular: 'Aula', icon: 'building', searchPlaceholder: 'Buscar por código o tipo…', allowDelete: true,
  fields: [
    { name: 'codigo', label: 'Código del aula', required: true, aliases: ['codigoAula'], placeholder: 'A-201' },
    { name: 'tipo', label: 'Tipo', type: 'select', required: true, options: tipos },
    { name: 'capacidad', label: 'Capacidad', type: 'number', required: true, min: 1, max: 1000 },
    { name: 'activo', label: 'Aula activa', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Código', value: (item) => <span className="code-pill">{String(firstValue(item, ['codigo', 'codigoAula']))}</span> },
    { label: 'Tipo', keys: ['tipo'] },
    { label: 'Capacidad', value: (item) => `${String(firstValue(item, ['capacidad']))} personas` },
  ],
  filters: [{ name: 'tipo', label: 'Todos los tipos', options: tipos }],
  transformPayload: (values: FormValues) => ({ codigo: values.codigo, tipo: values.tipo, capacidad: Number(values.capacidad), activo: Boolean(values.activo) }),
}
export function AulasPage() { return <ResourcePage config={config} /> }
