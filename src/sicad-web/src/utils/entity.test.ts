import { describe, expect, it } from 'vitest'
import { entityId, firstValue, initials, isActive } from './entity'

describe('utilidades de entidades', () => {
  it('acepta identificadores nuevos y heredados sin convertir UUID', () => {
    const uuid = 'bf768d36-1980-4a19-b470-3ee0bc637334'
    expect(entityId({ id: uuid })).toBe(uuid)
    expect(entityId({ idDocente: uuid })).toBe(uuid)
  })

  it('resuelve alias y estados', () => {
    expect(firstValue({ codigoCurso: 'INF-101' }, ['codigo', 'codigoCurso'])).toBe('INF-101')
    expect(isActive({ activo: false })).toBe(false)
    expect(isActive({ activa: true })).toBe(true)
  })

  it('genera iniciales accesibles', () => {
    expect(initials('María López Silva')).toBe('ML')
    expect(initials('')).toBe('S')
  })
})
