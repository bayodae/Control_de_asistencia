import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import type { EntityRecord } from '../types'
import {
  ResourceForm,
  recoveryPageAfterEmptyResult,
  type ResourceConfig,
} from './ResourcePage'

describe('recuperación de paginación', () => {
  it('retrocede a la última página disponible cuando la actual queda vacía', () => {
    expect(recoveryPageAfterEmptyResult(3, 2, 0)).toBe(2)
    expect(recoveryPageAfterEmptyResult(2, 1, 0)).toBe(1)
  })

  it('conserva la página si aún contiene registros', () => {
    expect(recoveryPageAfterEmptyResult(3, 3, 1)).toBe(3)
  })
})

describe('campos de recursos', () => {
  it('expone required y aria-required solo en los campos obligatorios', () => {
    const config: ResourceConfig<EntityRecord> = {
      endpoint: '/prueba',
      title: 'Prueba',
      description: 'Formulario de prueba',
      singular: 'Registro',
      icon: 'book',
      searchPlaceholder: 'Buscar',
      fields: [
        { name: 'nombre', label: 'Nombre', required: true },
        { name: 'nota', label: 'Nota' },
      ],
      columns: [],
    }

    render(<ResourceForm config={config} editing={null} busy={false} onSubmit={vi.fn()} onCancel={vi.fn()} />)

    expect(screen.getByLabelText(/Nombre/)).toBeRequired()
    expect(screen.getByLabelText(/Nombre/)).toHaveAttribute('aria-required', 'true')
    expect(screen.getByLabelText('Nota')).not.toBeRequired()
    expect(screen.getByLabelText('Nota')).not.toHaveAttribute('aria-required')
  })
})
