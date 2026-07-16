import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, ApiError, normalizePaged } from '../api/client'
import type { EntityRecord, FormValue, FormValues, PagedResponse, Role } from '../types'
import { entityId, firstValue, isActive } from '../utils/entity'
import { useDebouncedValue } from '../hooks/useDebouncedValue'
import { usePagedResource } from '../hooks/usePagedResource'
import { ConfirmDialog } from './ConfirmDialog'
import { EmptyState, ErrorState, LoadingState } from './DataState'
import { Icon, type IconName } from './Icon'
import { MetricCard } from './MetricCard'
import { Modal } from './Modal'
import { PageHeader } from './PageHeader'
import { Pagination } from './Pagination'
import { StatusBadge } from './StatusBadge'
import { useToast } from './Toast'
import { useAuth } from '../auth/AuthContext'

export interface SelectOption { value: string | number | boolean; label: string }

export interface FieldConfig {
  name: string
  label: string
  type?: 'text' | 'email' | 'tel' | 'number' | 'password' | 'select' | 'textarea' | 'date' | 'time' | 'checkbox'
  placeholder?: string
  required?: boolean
  aliases?: string[]
  options?: SelectOption[]
  optionsEndpoint?: string
  optionLabelKeys?: string[]
  optionLabel?: (item: EntityRecord) => string
  selectedOption?: (item: EntityRecord) => SelectOption | null
  min?: number
  max?: number
  maxDate?: string | (() => string)
  minLength?: number
  pattern?: RegExp
  patternMessage?: string
  createOnly?: boolean
  fullWidth?: boolean
  defaultValue?: FormValue | (() => FormValue)
}

export interface ColumnConfig<T extends EntityRecord> {
  label: string
  value?: (entity: T) => ReactNode
  keys?: string[]
  className?: string
}

export interface FilterConfig {
  name: string
  label: string
  options: SelectOption[]
}

export interface ResourceConfig<T extends EntityRecord> {
  endpoint: string
  title: string
  description: string
  singular: string
  icon: IconName
  searchPlaceholder: string
  fields: FieldConfig[]
  columns: ColumnConfig<T>[]
  filters?: FilterConfig[]
  allowDelete?: boolean
  showStatus?: boolean
  initialValues?: FormValues
  transformPayload?: (values: FormValues, editing: T | null) => Record<string, unknown>
  validate?: (values: FormValues) => Record<string, string>
  additionalActions?: (entity: T, reload: () => void) => ReactNode
  exportPath?: string
  exportFileName?: string
  permissions?: Partial<Record<'create' | 'edit' | 'delete' | 'state' | 'extra', Role[]>>
}

export function recoveryPageAfterEmptyResult(page: number, totalPages: number, itemCount: number): number {
  if (page <= 1 || itemCount > 0) return page
  return Math.max(1, Math.min(page - 1, totalPages || 1))
}

function resolveDefaultValue(field: FieldConfig): FormValue {
  const configured = typeof field.defaultValue === 'function' ? field.defaultValue() : field.defaultValue
  return configured ?? (field.type === 'checkbox' ? true : '')
}

function getInitialValues<T extends EntityRecord>(config: ResourceConfig<T>, entity: T | null): FormValues {
  const values: FormValues = { ...(config.initialValues ?? {}) }
  config.fields.forEach((field) => {
    const defaultValue = resolveDefaultValue(field)
    if (entity) {
      values[field.name] = firstValue(entity, [field.name, ...(field.aliases ?? [])], defaultValue)
    } else {
      values[field.name] = defaultValue
    }
  })
  return values
}

function validateField(field: FieldConfig, value: FormValue): string {
  const text = String(value ?? '').trim()
  if (field.required && (text === '' || value === false)) return `${field.label} es obligatorio.`
  if (!text) return ''
  if (field.type === 'email' && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(text)) return 'Ingresa un correo válido.'
  if (field.minLength && text.length < field.minLength) return `Debe tener al menos ${field.minLength} caracteres.`
  if (field.pattern && !field.pattern.test(text)) return field.patternMessage ?? 'El formato no es válido.'
  const numeric = Number(value)
  if (field.type === 'number' && field.min !== undefined && numeric < field.min) return `El valor mínimo es ${field.min}.`
  if (field.type === 'number' && field.max !== undefined && numeric > field.max) return `El valor máximo es ${field.max}.`
  return ''
}

export function ResourceForm<T extends EntityRecord>({
  config,
  editing,
  busy,
  onSubmit,
  onCancel,
}: {
  config: ResourceConfig<T>
  editing: T | null
  busy: boolean
  onSubmit: (values: FormValues) => void
  onCancel: () => void
}) {
  const [values, setValues] = useState<FormValues>(() => getInitialValues(config, editing))
  const [errors, setErrors] = useState<Record<string, string>>({})
  const [remoteOptions, setRemoteOptions] = useState<Record<string, SelectOption[]>>({})
  const [optionErrors, setOptionErrors] = useState<Record<string, string>>({})
  const [optionLoading, setOptionLoading] = useState<Record<string, boolean>>({})
  const [optionSearch, setOptionSearch] = useState<Record<string, string>>({})
  const [optionHasMore, setOptionHasMore] = useState<Record<string, boolean>>({})

  useEffect(() => setValues(getInitialValues(config, editing)), [config, editing])

  const loadRemoteOptions = useCallback(async (field: FieldConfig, search = '', selectedId = '') => {
    if (!field.optionsEndpoint) return
    const endpoint = field.optionsEndpoint
    setOptionLoading((current) => ({ ...current, [field.name]: true }))
    setOptionErrors((current) => ({ ...current, [field.name]: '' }))
    try {
      const first = normalizePaged(await api.get<PagedResponse<EntityRecord> | EntityRecord[]>(endpoint, { page: 1, pageSize: 100, activo: true, search }), 1, 100)
      const items = [...first.items]
      if (selectedId && !items.some((item) => entityId(item) === selectedId) && !endpoint.endsWith('/opciones')) {
        try { items.unshift(await api.get<EntityRecord>(`${endpoint}/${selectedId}`)) } catch { /* The search control can still locate another option. */ }
      }
      const unique = new Map(items.map((item) => [entityId(item), item]))
      const options: SelectOption[] = [...unique.values()].map((item) => ({
        value: entityId(item),
        label: field.optionLabel?.(item) ?? String(firstValue(item, field.optionLabelKeys ?? ['nombre', 'codigo'], `#${entityId(item)}`)),
      }))
      const selectedOption = editing ? field.selectedOption?.(editing) : null
      if (selectedOption && selectedId && !options.some((option) => String(option.value) === selectedId)) {
        options.unshift(selectedOption)
      }
      setRemoteOptions((current) => ({
        ...current,
        [field.name]: options,
      }))
      setOptionHasMore((current) => ({ ...current, [field.name]: first.totalPages > 1 }))
    } catch (reason) {
      setRemoteOptions((current) => ({ ...current, [field.name]: [] }))
      setOptionErrors((current) => ({ ...current, [field.name]: reason instanceof Error ? reason.message : 'No se pudieron cargar las opciones.' }))
    } finally {
      setOptionLoading((current) => ({ ...current, [field.name]: false }))
    }
  }, [editing])

  useEffect(() => {
    config.fields.filter((field) => field.optionsEndpoint).forEach((field) => void loadRemoteOptions(field, '', String(values[field.name] ?? '')))
    // Initial option loading follows the form entity; searches are explicit to avoid request storms.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [config.fields, editing, loadRemoteOptions])

  const setValue = (name: string, value: FormValue) => {
    setValues((current) => ({ ...current, [name]: value }))
    setErrors((current) => ({ ...current, [name]: '' }))
  }

  const handleSubmit = (event: React.FormEvent) => {
    event.preventDefault()
    const nextErrors: Record<string, string> = {}
    config.fields.filter((field) => !(editing && field.createOnly)).forEach((field) => {
      const error = validateField(field, values[field.name] ?? '')
      if (error) nextErrors[field.name] = error
    })
    Object.assign(nextErrors, config.validate?.(values) ?? {})
    setErrors(nextErrors)
    if (Object.keys(nextErrors).length === 0) onSubmit(values)
  }

  return (
    <form onSubmit={handleSubmit} noValidate>
      <div className="form-grid">
        {config.fields.filter((field) => !(editing && field.createOnly)).map((field) => {
          const id = `resource-${field.name}`
          const options = field.options ?? remoteOptions[field.name] ?? []
          const common = {
            id,
            name: field.name,
            disabled: busy,
            required: Boolean(field.required),
            'aria-required': field.required ? true : undefined,
            'aria-invalid': Boolean(errors[field.name]),
            'aria-describedby': errors[field.name] ? `${id}-error` : undefined,
          }
          return (
            <div className={`form-field${field.fullWidth ? ' form-field--full' : ''}`} key={field.name}>
              {field.type !== 'checkbox' && <label htmlFor={id}>{field.label}{field.required && <span aria-hidden="true"> *</span>}</label>}
              {field.type === 'select' ? (
                <>
                  {field.optionsEndpoint && <div className="option-lookup">
                    <input aria-label={`Buscar opciones de ${field.label}`} placeholder="Escribe un código o nombre" value={optionSearch[field.name] ?? ''} onChange={(event) => setOptionSearch((current) => ({ ...current, [field.name]: event.target.value }))} onKeyDown={(event) => { if (event.key === 'Enter') { event.preventDefault(); void loadRemoteOptions(field, optionSearch[field.name] ?? '', String(values[field.name] ?? '')) } }} />
                    <button className="button button--secondary" type="button" disabled={optionLoading[field.name]} onClick={() => void loadRemoteOptions(field, optionSearch[field.name] ?? '', String(values[field.name] ?? ''))}>Buscar</button>
                  </div>}
                  <select {...common} disabled={busy || optionLoading[field.name]} value={String(values[field.name] ?? '')} onChange={(event) => setValue(field.name, event.target.value)}>
                    <option value="">{optionLoading[field.name] ? 'Cargando opciones…' : 'Seleccionar…'}</option>
                    {options.map((option) => <option key={String(option.value)} value={String(option.value)}>{option.label}</option>)}
                  </select>
                  {optionHasMore[field.name] && <small className="field-help">Hay más resultados. Usa la búsqueda para encontrar una opción específica.</small>}
                </>
              ) : field.type === 'textarea' ? (
                <textarea {...common} rows={3} placeholder={field.placeholder} value={String(values[field.name] ?? '')} onChange={(event) => setValue(field.name, event.target.value)} />
              ) : field.type === 'checkbox' ? (
                <label className="checkbox-field" htmlFor={id}>
                  <input {...common} type="checkbox" checked={Boolean(values[field.name])} onChange={(event) => setValue(field.name, event.target.checked)} />
                  <span>{field.label}</span>
                </label>
              ) : (
                <input
                  {...common}
                  type={field.type ?? 'text'}
                  placeholder={field.placeholder}
                  min={field.min}
                  max={field.type === 'date'
                    ? (typeof field.maxDate === 'function' ? field.maxDate() : field.maxDate)
                    : field.max}
                  value={field.type === 'time' ? String(values[field.name] ?? '').slice(0, 5) : String(values[field.name] ?? '')}
                  onChange={(event) => setValue(field.name, field.type === 'number' ? Number(event.target.value) : event.target.value)}
                />
              )}
              {errors[field.name] && <small className="field-error" id={`${id}-error`}>{errors[field.name]}</small>}
              {optionErrors[field.name] && <small className="field-error option-error">{optionErrors[field.name]} <button type="button" onClick={() => void loadRemoteOptions(field)}>Reintentar</button></small>}
            </div>
          )
        })}
      </div>
      <div className="form-actions">
        <button type="button" className="button button--ghost" onClick={onCancel} disabled={busy}>Cancelar</button>
        <button type="submit" className="button button--primary" disabled={busy}>{busy ? 'Guardando…' : editing ? 'Guardar cambios' : `Registrar ${config.singular.toLowerCase()}`}</button>
      </div>
    </form>
  )
}

export function ResourcePage<T extends EntityRecord>({ config }: { config: ResourceConfig<T> }) {
  const { notify } = useToast()
  const { user } = useAuth()
  const [search, setSearch] = useState('')
  const debouncedSearch = useDebouncedValue(search)
  const [page, setPage] = useState(1)
  const [pageSize, setPageSize] = useState(10)
  const [activeFilter, setActiveFilter] = useState<boolean | ''>('')
  const [extraFilters, setExtraFilters] = useState<Record<string, string>>({})
  const [modalOpen, setModalOpen] = useState(false)
  const [editing, setEditing] = useState<T | null>(null)
  const [deleting, setDeleting] = useState<T | null>(null)
  const [busy, setBusy] = useState(false)
  const managementRoles: Role[] = ['Administrador', 'Supervisor']
  const allowed = (action: 'create' | 'edit' | 'delete' | 'state' | 'extra') => (config.permissions?.[action] ?? managementRoles).includes(user?.rol ?? 'Docente')
  const canCreate = allowed('create')
  const canEdit = allowed('edit')
  const canDelete = Boolean(config.allowDelete && allowed('delete'))
  const canState = allowed('state')
  const canExtra = allowed('extra')
  const hasRowActions = canEdit || canDelete || (config.showStatus !== false && canState) || (Boolean(config.additionalActions) && canExtra)

  const query = useMemo(() => ({ search: debouncedSearch, page, pageSize, activo: activeFilter, ...extraFilters }), [debouncedSearch, page, pageSize, activeFilter, extraFilters])
  const { data, loading, error, reload } = usePagedResource<T>(config.endpoint, query)

  useEffect(() => setPage(1), [debouncedSearch, activeFilter, extraFilters])
  useEffect(() => {
    if (loading || error) return
    const recoveryPage = recoveryPageAfterEmptyResult(page, data.totalPages, data.items.length)
    if (recoveryPage !== page) setPage(recoveryPage)
  }, [data.items.length, data.totalPages, error, loading, page])
  const visibleActive = data.items.filter(isActive).length

  const closeForm = () => { if (!busy) { setModalOpen(false); setEditing(null) } }
  const openCreate = () => { setEditing(null); setModalOpen(true) }
  const openEdit = (entity: T) => { setEditing(entity); setModalOpen(true) }

  const submit = async (values: FormValues) => {
    setBusy(true)
    try {
      const payload = config.transformPayload ? config.transformPayload(values, editing) : values
      if (editing) await api.put(`${config.endpoint}/${entityId(editing)}`, payload)
      else await api.post(config.endpoint, payload)
      notify(`${config.singular} ${editing ? 'actualizado' : 'registrado'} correctamente.`)
      setModalOpen(false)
      setEditing(null)
      reload()
    } catch (reason) {
      notify(reason instanceof Error ? reason.message : 'No se pudo guardar el registro.', 'error')
    } finally { setBusy(false) }
  }

  const toggleActive = async (entity: T) => {
    setBusy(true)
    try {
      const active = !isActive(entity)
      await api.patch(`${config.endpoint}/${entityId(entity)}/estado`, { activo: active })
      notify(`${config.singular} ${active ? 'activado' : 'desactivado'} correctamente.`)
      reload()
    } catch (reason) {
      notify(reason instanceof Error ? reason.message : 'No se pudo cambiar el estado.', 'error')
    } finally { setBusy(false) }
  }

  const confirmDelete = async () => {
    if (!deleting) return
    setBusy(true)
    try {
      await api.delete(`${config.endpoint}/${entityId(deleting)}`)
      notify(`${config.singular} eliminado correctamente.`)
      setDeleting(null)
      reload()
    } catch (reason) {
      const message = reason instanceof ApiError && reason.status === 409
        ? 'No se puede eliminar porque tiene información relacionada. Puedes desactivarlo.'
        : reason instanceof Error ? reason.message : 'No se pudo eliminar el registro.'
      notify(message, 'error')
    } finally { setBusy(false) }
  }

  const resetFilters = useCallback(() => {
    setSearch('')
    setActiveFilter('')
    setExtraFilters({})
    setPage(1)
  }, [])

  const exportData = async () => {
    setBusy(true)
    try {
      await api.download(config.exportPath ?? `${config.endpoint}/export`, config.exportFileName ?? 'reporte.csv', query)
      notify('El archivo se exportó correctamente.')
    } catch (reason) {
      notify(reason instanceof Error ? reason.message : 'No se pudo exportar la información.', 'error')
    } finally { setBusy(false) }
  }

  return (
    <div className="page-stack">
      <PageHeader title={config.title} description={config.description} actions={<>
        {config.exportPath && <button className="button button--secondary" onClick={() => void exportData()} disabled={busy}><Icon name="download" /> Exportar</button>}
        {canCreate && <button className="button button--primary" onClick={openCreate}><Icon name="plus" /> Nuevo {config.singular}</button>}
      </>} />
      <section className="metrics-grid metrics-grid--three" aria-label="Resumen">
        <MetricCard icon={config.icon} label={`Total de ${config.title.toLowerCase()}`} value={data.total} tone="blue" />
        {config.showStatus === false ? <>
          <MetricCard icon="check" label="Registros en esta página" value={data.items.length} tone="green" />
          <MetricCard icon="book" label="Páginas de resultados" value={data.totalPages} tone="purple" />
        </> : <>
          <MetricCard icon="check" label="Activos en esta página" value={visibleActive} tone="green" />
          <MetricCard icon="alert" label="Inactivos en esta página" value={data.items.length - visibleActive} tone="amber" />
        </>}
      </section>
      <section className="card filter-bar" aria-label="Filtros">
        <label className="search-box"><span className="sr-only">Buscar</span><Icon name="search" /><input value={search} onChange={(event) => setSearch(event.target.value)} placeholder={config.searchPlaceholder} /></label>
        {config.filters?.map((filter) => (
          <label key={filter.name}><span className="sr-only">{filter.label}</span><select value={extraFilters[filter.name] ?? ''} onChange={(event) => setExtraFilters((current) => ({ ...current, [filter.name]: event.target.value }))}><option value="">{filter.label}</option>{filter.options.map((option) => <option key={String(option.value)} value={String(option.value)}>{option.label}</option>)}</select></label>
        ))}
        {config.showStatus !== false && <label><span className="sr-only">Filtrar por estado</span><select value={String(activeFilter)} onChange={(event) => setActiveFilter(event.target.value === '' ? '' : event.target.value === 'true')}><option value="">Todos los estados</option><option value="true">Activos</option><option value="false">Inactivos</option></select></label>}
        {(search || activeFilter !== '' || Object.values(extraFilters).some(Boolean)) && <button className="button button--ghost" onClick={resetFilters}><Icon name="close" /> Limpiar</button>}
      </section>
      <section className="card table-card" aria-label={`Listado de ${config.title.toLowerCase()}`}>
        {loading ? <LoadingState /> : error ? <ErrorState message={error} onRetry={reload} /> : data.items.length === 0 ? <EmptyState action={canCreate ? <button className="button button--primary" onClick={openCreate}><Icon name="plus" /> Registrar {config.singular.toLowerCase()}</button> : undefined} /> : (
          <>
            <div className="table-scroll">
              <table>
                <thead><tr>{config.columns.map((column) => <th key={column.label}>{column.label}</th>)}{config.showStatus !== false && <th>Estado</th>}{hasRowActions && <th>Acciones</th>}</tr></thead>
                <tbody>{data.items.map((entity) => (
                  <tr key={entityId(entity)}>
                    {config.columns.map((column) => <td key={column.label} data-label={column.label} className={column.className}>{column.value ? column.value(entity) : String(firstValue(entity, column.keys ?? [], '—'))}</td>)}
                    {config.showStatus !== false && <td data-label="Estado"><StatusBadge active={isActive(entity)} /></td>}
                    {hasRowActions && <td data-label="Acciones"><div className="row-actions">
                      {canEdit && <button className="icon-button icon-button--edit" onClick={() => openEdit(entity)} aria-label={`Editar ${config.singular.toLowerCase()}`} title="Editar"><Icon name="edit" /></button>}
                      {config.showStatus !== false && canState && <button className={`icon-button ${isActive(entity) ? 'icon-button--danger' : 'icon-button--success'}`} onClick={() => void toggleActive(entity)} disabled={busy} aria-label={`${isActive(entity) ? 'Desactivar' : 'Activar'} ${config.singular.toLowerCase()}`} title={isActive(entity) ? 'Desactivar' : 'Activar'}><Icon name={isActive(entity) ? 'eyeOff' : 'eye'} /></button>}
                      {canExtra && config.additionalActions?.(entity, reload)}
                      {canDelete && <button className="icon-button icon-button--danger" onClick={() => setDeleting(entity)} aria-label={`Eliminar ${config.singular.toLowerCase()}`} title="Eliminar"><Icon name="trash" /></button>}
                    </div></td>}
                  </tr>
                ))}</tbody>
              </table>
            </div>
            <Pagination page={data.page} pageSize={data.pageSize} total={data.total} totalPages={data.totalPages} onPageChange={setPage} onPageSizeChange={(size) => { setPageSize(size); setPage(1) }} />
          </>
        )}
      </section>
      <Modal open={modalOpen} title={editing ? `Editar ${config.singular.toLowerCase()}` : `Nuevo ${config.singular.toLowerCase()}`} description="Completa los campos obligatorios marcados con *." onClose={closeForm} size="large">
        <ResourceForm config={config} editing={editing} busy={busy} onSubmit={(values) => void submit(values)} onCancel={closeForm} />
      </Modal>
      <ConfirmDialog open={Boolean(deleting)} title={`Eliminar ${config.singular.toLowerCase()}`} message="Esta acción puede afectar información relacionada y no se puede deshacer. ¿Deseas continuar?" confirmLabel="Sí, eliminar" danger busy={busy} onConfirm={() => void confirmDelete()} onClose={() => !busy && setDeleting(null)} />
    </div>
  )
}
