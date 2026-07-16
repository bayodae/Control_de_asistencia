import { useEffect, useMemo, useState } from 'react'
import { api, normalizePaged } from '../api/client'
import { endpoints } from '../api/endpoints'
import { EmptyState, ErrorState, LoadingState } from '../components/DataState'
import { Icon } from '../components/Icon'
import { MetricCard } from '../components/MetricCard'
import { PageHeader } from '../components/PageHeader'
import { ToneBadge } from '../components/StatusBadge'
import { useToast } from '../components/Toast'
import type { Asistencia, PagedResponse } from '../types'
import { entityId, firstValue, formatDateTime, todayInLima } from '../utils/entity'

function escapeCsv(value: unknown): string {
  const raw = String(value ?? '')
  const text = /^[\t\r ]*[=+\-@]/.test(raw) ? `'${raw}` : raw
  return `"${text.replaceAll('"', '""')}"`
}

export function ReportsPage() {
  const { notify } = useToast()
  const [dateFrom, setDateFrom] = useState(() => `${todayInLima().slice(0, 8)}01`)
  const [dateTo, setDateTo] = useState(todayInLima)
  const [estado, setEstado] = useState('')
  const [items, setItems] = useState<Asistencia[]>([])
  const [loading, setLoading] = useState(true)
  const [error, setError] = useState('')
  const [partial, setPartial] = useState(false)
  const [reloadKey, setReloadKey] = useState(0)
  const today = todayInLima()
  const query = useMemo(() => ({ desde: dateFrom, hasta: dateTo, estado }), [dateFrom, dateTo, estado])

  useEffect(() => {
    let cancelled = false
    const load = async () => {
      setLoading(true); setError(''); setItems([]); setPartial(false)
      try {
        const first = normalizePaged(await api.get<PagedResponse<Asistencia> | Asistencia[]>(endpoints.asistencias, { ...query, page: 1, pageSize: 100 }), 1, 100)
        const all = [...first.items]
        const pagesToLoad = Math.min(first.totalPages, 50)
        setPartial(first.totalPages > pagesToLoad)
        for (let page = 2; page <= pagesToLoad; page += 1) {
          const next = normalizePaged(await api.get<PagedResponse<Asistencia> | Asistencia[]>(endpoints.asistencias, { ...query, page, pageSize: 100 }), page, 100)
          all.push(...next.items)
          if (cancelled) return
        }
        if (!cancelled) setItems(all)
      } catch (reason) {
        if (!cancelled) {
          setItems([])
          setPartial(false)
          setError(reason instanceof Error ? reason.message : 'No se pudo generar el reporte.')
        }
      } finally { if (!cancelled) setLoading(false) }
    }
    void load()
    return () => { cancelled = true }
  }, [query, reloadKey])

  const counts = useMemo(() => items.reduce<Record<string, number>>((result, item) => {
    const status = String(firstValue(item, ['estado'], 'Sin estado'))
    result[status] = (result[status] ?? 0) + 1
    return result
  }, {}), [items])
  const attendanceRate = items.length ? Math.round(((counts.Presente ?? 0) + (counts.Justificado ?? 0)) / items.length * 100) : 0

  const exportCsv = () => {
    if (!items.length) { notify('No hay registros para exportar.', 'info'); return }
    if (partial) notify('El periodo supera 5 000 registros; el CSV contiene los primeros 5 000. Acota las fechas para un reporte completo.', 'info')
    const rows = [
      ['Fecha', 'Docente', 'Curso', 'Estado', 'Observación'],
      ...items.map((item) => [firstValue(item, ['fecha']), firstValue(item, ['docente']), firstValue(item, ['curso']), firstValue(item, ['estado']), firstValue(item, ['observacion'])]),
    ]
    const csv = `\uFEFF${rows.map((row) => row.map(escapeCsv).join(',')).join('\r\n')}`
    const url = URL.createObjectURL(new Blob([csv], { type: 'text/csv;charset=utf-8' }))
    const anchor = document.createElement('a')
    anchor.href = url
    anchor.download = `reporte-asistencias-${dateFrom}-${dateTo}.csv`
    anchor.click()
    URL.revokeObjectURL(url)
    notify('Reporte exportado correctamente.')
  }

  return (
    <div className="page-stack">
      <PageHeader title="Reportes de Asistencia" description="Analiza el cumplimiento docente por periodo y estado." actions={<button className="button button--primary" onClick={exportCsv}><Icon name="download" /> Exportar CSV</button>} />
      <section className="card filter-bar report-filters" aria-label="Filtros del reporte">
        <label><span>Desde</span><input type="date" value={dateFrom} max={dateTo} onChange={(event) => setDateFrom(event.target.value)} /></label>
        <label><span>Hasta</span><input type="date" value={dateTo} min={dateFrom} max={today} onChange={(event) => setDateTo(event.target.value)} /></label>
        <label><span>Estado</span><select value={estado} onChange={(event) => setEstado(event.target.value)}><option value="">Todos los estados</option><option>Presente</option><option>Ausente</option><option>Tardanza</option><option>Justificado</option></select></label>
      </section>
      <section className="metrics-grid" aria-label="Indicadores del reporte">
        <MetricCard icon="check" label="Registros del periodo" value={items.length} tone="blue" />
        <MetricCard icon="check" label="Presentes" value={counts.Presente ?? 0} tone="green" />
        <MetricCard icon="alert" label="Ausencias" value={counts.Ausente ?? 0} tone="red" />
        <MetricCard icon="chart" label="Tasa de cumplimiento" value={`${attendanceRate}%`} tone="purple" />
      </section>
      {partial && <div className="form-alert report-notice" role="status"><Icon name="alert" /><span>El periodo supera 5 000 registros. Los indicadores y la tabla muestran los primeros 5 000; reduce el rango de fechas para obtener el total completo.</span></div>}
      <section className="card table-card">
        <div className="section-heading"><div><h2>Detalle de asistencias</h2><p>{dateFrom} al {dateTo}</p></div></div>
        {loading ? <LoadingState /> : error ? <ErrorState message={error} onRetry={() => setReloadKey((value) => value + 1)} /> : !items.length ? <EmptyState title="Sin datos para este periodo" message="Prueba ampliando el rango de fechas o cambiando el estado." /> : <div className="table-scroll"><table><thead><tr><th>Fecha</th><th>Docente</th><th>Curso</th><th>Estado</th><th>Observación</th></tr></thead><tbody>{items.map((item) => <tr key={entityId(item)}><td data-label="Fecha">{formatDateTime(firstValue(item, ['fecha']))}</td><td data-label="Docente"><strong>{String(firstValue(item, ['docente']))}</strong></td><td data-label="Curso">{String(firstValue(item, ['curso']))}</td><td data-label="Estado"><ToneBadge value={String(firstValue(item, ['estado']))} /></td><td data-label="Observación">{String(firstValue(item, ['observacion'], '—'))}</td></tr>)}</tbody></table></div>}
      </section>
    </div>
  )
}
