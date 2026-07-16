import { endpoints } from '../api/endpoints'
import { ResourcePage, type ResourceConfig } from '../components/ResourcePage'
import { StatusBadge } from '../components/StatusBadge'
import type { Docente, FormValues } from '../types'
import { firstValue, initials } from '../utils/entity'

const config: ResourceConfig<Docente> = {
  endpoint: endpoints.docentes,
  title: 'Gestión de Docentes',
  description: 'Administra la información personal y académica del equipo docente.',
  singular: 'Docente',
  icon: 'users',
  searchPlaceholder: 'Buscar por nombre, DNI, código o correo…',
  allowDelete: true,
  fields: [
    { name: 'dni', label: 'DNI', required: true, pattern: /^\d{8}$/, patternMessage: 'El DNI debe tener 8 dígitos.', placeholder: '12345678' },
    { name: 'codigo', label: 'Código docente', required: true, aliases: ['codigoDocente'], placeholder: 'DOC-001' },
    { name: 'nombres', label: 'Nombres', required: true },
    { name: 'apellidos', label: 'Apellidos', required: true },
    { name: 'correo', label: 'Correo institucional', type: 'email', required: true, aliases: ['email'] },
    { name: 'telefono', label: 'Teléfono', type: 'tel', pattern: /^\+?[0-9 ]{7,15}$/, patternMessage: 'Ingresa entre 7 y 15 dígitos; se admite + y espacios.' },
    { name: 'categoria', label: 'Categoría', type: 'select', required: true, options: [{ value: 'Principal', label: 'Principal' }, { value: 'Asociado', label: 'Asociado' }, { value: 'Auxiliar', label: 'Auxiliar' }, { value: 'Contratado', label: 'Contratado' }] },
    { name: 'especialidad', label: 'Especialidad', fullWidth: true },
    { name: 'activo', label: 'Docente activo', type: 'checkbox', defaultValue: true },
  ],
  columns: [
    { label: 'Docente', value: (item) => { const name = String(firstValue(item, ['nombreCompleto'], `${firstValue(item, ['nombres'])} ${firstValue(item, ['apellidos'])}`)); return <div className="identity-cell"><span className="avatar avatar--small">{initials(name)}</span><span><strong>{name}</strong><small>{String(firstValue(item, ['codigo', 'codigoDocente']))} · DNI {String(firstValue(item, ['dni'], '—'))}</small></span></div> } },
    { label: 'Correo', keys: ['correo', 'email'] },
    { label: 'Teléfono', keys: ['telefono'] },
    { label: 'Categoría', value: (item) => <StatusBadge active activeLabel={String(firstValue(item, ['categoria'], 'Sin categoría'))} /> },
    { label: 'Especialidad', keys: ['especialidad'] },
  ],
  filters: [{ name: 'categoria', label: 'Todas las categorías', options: [{ value: 'Principal', label: 'Principal' }, { value: 'Asociado', label: 'Asociado' }, { value: 'Auxiliar', label: 'Auxiliar' }, { value: 'Contratado', label: 'Contratado' }] }],
  transformPayload: (values: FormValues) => ({ ...values, activo: Boolean(values.activo) }),
}

export function DocentesPage() { return <ResourcePage config={config} /> }
