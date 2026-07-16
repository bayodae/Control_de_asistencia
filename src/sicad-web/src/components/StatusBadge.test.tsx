import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ToneBadge } from './StatusBadge'

describe('ToneBadge', () => {
  it.each([
    ['Crítica', 'badge--danger'],
    ['Advertencia', 'badge--warning'],
    ['Informativa', 'badge--info'],
  ])('asigna a %s su tono semántico', (value, className) => {
    render(<ToneBadge value={value} />)
    expect(screen.getByText(value)).toHaveClass(className)
  })
})
