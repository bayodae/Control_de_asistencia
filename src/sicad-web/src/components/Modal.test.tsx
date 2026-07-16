import { useState } from 'react'
import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Modal } from './Modal'

function ModalWithChangingCloseHandler() {
  const [value, setValue] = useState('')

  return (
    <Modal open title="Editar registro" onClose={() => undefined}>
      <label htmlFor="modal-value">Nombre</label>
      <input id="modal-value" value={value} onChange={(event) => setValue(event.target.value)} />
    </Modal>
  )
}

describe('Modal', () => {
  it('conserva el foco cuando su contenido cambia y onClose se recrea', async () => {
    const user = userEvent.setup()
    render(<ModalWithChangingCloseHandler />)

    await waitFor(() => expect(screen.getByRole('button', { name: 'Cerrar ventana' })).toHaveFocus())
    const input = screen.getByLabelText('Nombre')
    await user.click(input)
    await user.type(input, 'Ada')

    expect(input).toHaveValue('Ada')
    expect(input).toHaveFocus()
  })
})
