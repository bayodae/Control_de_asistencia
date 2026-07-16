import { Icon } from './Icon'

export function LoadingState({
  message = 'Cargando información…',
  fullPage = false,
}: {
  message?: string
  fullPage?: boolean
}) {
  return (
    <div className={`data-state${fullPage ? ' data-state--full' : ''}`} role="status" aria-live="polite">
      <span className="spinner" aria-hidden="true" />
      <p>{message}</p>
    </div>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="data-state data-state--error" role="alert">
      <span className="data-state__icon"><Icon name="alert" /></span>
      <strong>No pudimos cargar esta información</strong>
      <p>{message}</p>
      {onRetry && <button className="button button--secondary" onClick={onRetry}><Icon name="refresh" /> Reintentar</button>}
    </div>
  )
}

export function EmptyState({
  title = 'No hay registros',
  message = 'Ajusta los filtros o registra un nuevo elemento.',
  action,
}: {
  title?: string
  message?: string
  action?: React.ReactNode
}) {
  return (
    <div className="data-state">
      <span className="data-state__icon"><Icon name="search" /></span>
      <strong>{title}</strong>
      <p>{message}</p>
      {action}
    </div>
  )
}
