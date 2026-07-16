export function StatusBadge({ active, activeLabel = 'Activo', inactiveLabel = 'Inactivo' }: { active: boolean; activeLabel?: string; inactiveLabel?: string }) {
  return <span className={`badge ${active ? 'badge--success' : 'badge--muted'}`}>{active ? activeLabel : inactiveLabel}</span>
}

export function ToneBadge({ value }: { value: string }) {
  const normalized = value.normalize('NFD').replace(/\p{Diacritic}/gu, '').toLowerCase()
  const tone = normalized.includes('admin') || normalized.includes('alta') || normalized.includes('ausente') || normalized.includes('critica')
    ? 'danger'
    : normalized.includes('advertencia')
      ? 'warning'
      : normalized.includes('informativa')
        ? 'info'
        : normalized.includes('super') || normalized.includes('media') || normalized.includes('tardanza')
          ? 'purple'
          : normalized.includes('presente') || normalized.includes('baja') || normalized.includes('justificado')
            ? 'success'
            : 'blue'
  return <span className={`badge badge--${tone}`}>{value}</span>
}
