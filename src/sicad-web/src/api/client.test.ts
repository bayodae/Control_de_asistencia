import { beforeEach, describe, expect, it, vi } from 'vitest'
import { api, apiRequest, clearAccessToken, getAccessToken, normalizePaged, normalizeSession, setAccessToken } from './client'

describe('cliente API', () => {
  beforeEach(() => {
    sessionStorage.clear()
    vi.restoreAllMocks()
  })

  it('conserva el UUID del usuario y normaliza la sesión', () => {
    const user = normalizeSession({
      token: 'jwt',
      usuario: {
        id: '2d2c83cc-7d53-4eef-b0cf-98b181e22bbf',
        username: 'admin.sicad',
        email: 'admin@unsaac.edu.pe',
        rol: 'Administrador',
        activo: true,
      },
    })
    expect(user.id).toBe('2d2c83cc-7d53-4eef-b0cf-98b181e22bbf')
    expect(user.username).toBe('admin.sicad')
    expect(user.rol).toBe('Administrador')
  })

  it('normaliza respuestas paginadas y arreglos heredados', () => {
    expect(normalizePaged([{ id: 'a' }, { id: 'b' }], 1, 10)).toMatchObject({ total: 2, totalPages: 1 })
    expect(normalizePaged({ items: [{ id: 'a' }], page: 2, pageSize: 5, total: 11, totalPages: 3 })).toMatchObject({ page: 2, total: 11, totalPages: 3 })
  })

  it('guarda el token solo en sessionStorage y lo adjunta como Bearer', async () => {
    setAccessToken('token-seguro')
    const fetchMock = vi.fn().mockResolvedValue(new Response(JSON.stringify({ ok: true }), {
      status: 200,
      headers: { 'Content-Type': 'application/json' },
    }))
    vi.stubGlobal('fetch', fetchMock)
    await apiRequest('/prueba')
    const headers = fetchMock.mock.calls[0][1].headers as Headers
    expect(headers.get('Authorization')).toBe('Bearer token-seguro')
    expect(getAccessToken()).toBe('token-seguro')
    clearAccessToken()
    expect(getAccessToken()).toBeNull()
  })

  it('convierte ProblemDetails en un error legible', async () => {
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify({
      title: 'Validación fallida',
      status: 400,
      errors: { dni: ['El DNI ya existe.'] },
    }), { status: 400, headers: { 'Content-Type': 'application/problem+json' } })))
    await expect(apiRequest('/docentes')).rejects.toThrow('El DNI ya existe.')
  })

  it('cierra la sesión también cuando una descarga recibe 401', async () => {
    setAccessToken('token-expirado')
    const unauthorized = vi.fn()
    window.addEventListener('sicad:unauthorized', unauthorized)
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(JSON.stringify({
      title: 'No autenticado',
    }), { status: 401, headers: { 'Content-Type': 'application/problem+json' } })))

    await expect(api.download('/secciones/export', 'horarios.csv')).rejects.toThrow('No autenticado')
    expect(getAccessToken()).toBeNull()
    expect(unauthorized).toHaveBeenCalledOnce()
    window.removeEventListener('sicad:unauthorized', unauthorized)
  })

  it('convierte un fallo de red durante una descarga en un error legible', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('Failed to fetch')))
    await expect(api.download('/secciones/export', 'horarios.csv')).rejects.toThrow(
      'No se pudo conectar con el servidor.',
    )
  })

  it('propaga AbortError sin convertirlo en un error de conexión', async () => {
    const controller = new AbortController()
    const fetchMock = vi.fn().mockImplementation((_url: string, init: RequestInit) =>
      new Promise((_resolve, reject) => {
        init.signal?.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError')))
      }))
    vi.stubGlobal('fetch', fetchMock)

    const request = api.get('/lento', undefined, controller.signal)
    controller.abort()

    await expect(request).rejects.toMatchObject({ name: 'AbortError' })
    expect(fetchMock.mock.calls[0][1].signal).toBe(controller.signal)
  })
})
