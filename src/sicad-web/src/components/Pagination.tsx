import { Icon } from './Icon'

export function Pagination({
  page,
  totalPages,
  total,
  pageSize,
  onPageChange,
  onPageSizeChange,
}: {
  page: number
  totalPages: number
  total: number
  pageSize: number
  onPageChange: (page: number) => void
  onPageSizeChange: (size: number) => void
}) {
  const first = total === 0 ? 0 : (page - 1) * pageSize + 1
  const last = Math.min(page * pageSize, total)
  return (
    <nav className="pagination" aria-label="Paginación de resultados">
      <p>Mostrando <strong>{first}–{last}</strong> de <strong>{total}</strong></p>
      <div className="pagination__controls">
        <label>
          <span className="sr-only">Registros por página</span>
          <select value={pageSize} onChange={(event) => onPageSizeChange(Number(event.target.value))}>
            <option value={10}>10 por página</option>
            <option value={20}>20 por página</option>
            <option value={50}>50 por página</option>
          </select>
        </label>
        <button className="icon-button" disabled={page <= 1} onClick={() => onPageChange(page - 1)} aria-label="Página anterior"><Icon name="chevronLeft" /></button>
        <span>Página {page} de {Math.max(1, totalPages)}</span>
        <button className="icon-button" disabled={page >= totalPages} onClick={() => onPageChange(page + 1)} aria-label="Página siguiente"><Icon name="chevronRight" /></button>
      </div>
    </nav>
  )
}
