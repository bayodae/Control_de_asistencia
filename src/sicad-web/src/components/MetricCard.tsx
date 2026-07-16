import type { IconName } from './Icon'
import { Icon } from './Icon'

export function MetricCard({
  label,
  value,
  icon,
  tone = 'blue',
  detail,
}: {
  label: string
  value: string | number
  icon: IconName
  tone?: 'blue' | 'green' | 'red' | 'amber' | 'purple'
  detail?: string
}) {
  return (
    <article className="metric-card">
      <span className={`metric-card__icon metric-card__icon--${tone}`}><Icon name={icon} /></span>
      <div><strong>{value}</strong><span>{label}</span>{detail && <small>{detail}</small>}</div>
    </article>
  )
}
