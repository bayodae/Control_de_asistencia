import type { EntityRecord, FormValue } from '../types'

export function firstValue(
  entity: EntityRecord,
  keys: string[],
  fallback: FormValue = '',
): FormValue {
  for (const key of keys) {
    const value = entity[key]
    if (typeof value === 'string' || typeof value === 'number' || typeof value === 'boolean') {
      return value
    }
  }
  return fallback
}

export function entityId(entity: EntityRecord): string {
  return String(
    firstValue(
      entity,
      [
        'id',
        'idUsuario',
        'idDocente',
        'idCurso',
        'idAula',
        'idGrupo',
        'idSeccion',
        'idAsistencia',
        'idAlerta',
      ],
      '',
    ),
  )
}

export function isActive(entity: EntityRecord): boolean {
  return Boolean(firstValue(entity, ['activo', 'activa'], true))
}

export function initials(value: string): string {
  const parts = value.trim().split(/\s+/).filter(Boolean)
  if (!parts.length) return 'S'
  return parts.slice(0, 2).map((part) => part[0]).join('').toUpperCase()
}

export function formatDateTime(value: unknown): string {
  if (!value) return 'Sin registro'
  const text = String(value)
  const dateOnly = /^(\d{4})-(\d{2})-(\d{2})$/.exec(text)
  if (dateOnly) return `${dateOnly[3]}/${dateOnly[2]}/${dateOnly[1]}`
  const date = new Date(text)
  if (Number.isNaN(date.valueOf())) return text
  return new Intl.DateTimeFormat('es-PE', {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'America/Lima',
  }).format(date)
}

export function todayInLima(): string {
  const parts = new Intl.DateTimeFormat('en-CA', {
    timeZone: 'America/Lima',
    year: 'numeric',
    month: '2-digit',
    day: '2-digit',
  }).formatToParts(new Date())
  const value = Object.fromEntries(parts.map((part) => [part.type, part.value]))
  return `${value.year}-${value.month}-${value.day}`
}

export function timeWithSeconds(value: FormValue): string | null {
  const time = String(value ?? '').trim()
  if (!time) return null
  return /^\d{2}:\d{2}$/.test(time) ? `${time}:00` : time
}
