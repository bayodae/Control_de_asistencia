import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { AppShell } from './AppShell'

vi.mock('../auth/AuthContext', () => ({
  useAuth: () => ({
    user: { id: '1', username: 'docente', email: 'docente@unsaac.edu.pe', rol: 'Docente', activo: true },
    logout: vi.fn(),
  }),
}))

function setMobileViewport(matches: boolean) {
  window.matchMedia = vi.fn().mockReturnValue({
    matches,
    media: '(max-width: 860px)',
    onchange: null,
    addListener: vi.fn(),
    removeListener: vi.fn(),
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(),
  })
}

function renderShell() {
  return render(
    <MemoryRouter>
      <Routes>
        <Route element={<AppShell />}>
          <Route index element={<p>Contenido</p>} />
        </Route>
      </Routes>
    </MemoryRouter>,
  )
}

describe('navegación móvil', () => {
  beforeEach(() => setMobileViewport(true))

  it('retira el sidebar cerrado del foco y del árbol de accesibilidad', async () => {
    const user = userEvent.setup()
    renderShell()
    const sidebar = document.getElementById('primary-sidebar')
    const menu = screen.getByRole('button', { name: 'Abrir menú' })

    expect(sidebar).toHaveAttribute('aria-hidden', 'true')
    expect(sidebar).toHaveAttribute('inert')
    expect(menu).toHaveAttribute('aria-expanded', 'false')

    await user.click(menu)

    expect(sidebar).toHaveAttribute('aria-hidden', 'false')
    expect(sidebar).not.toHaveAttribute('inert')
    expect(menu).toHaveAttribute('aria-expanded', 'true')
  })

  it('mantiene el sidebar disponible en escritorio', () => {
    setMobileViewport(false)
    renderShell()
    const sidebar = document.getElementById('primary-sidebar')
    expect(sidebar).toHaveAttribute('aria-hidden', 'false')
    expect(sidebar).not.toHaveAttribute('inert')
  })
})
