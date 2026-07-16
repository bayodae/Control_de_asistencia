import type {
  ApiQuery,
  LoginResponse,
  PagedResponse,
  ProblemDetails,
  UserSession,
} from '../types'

const rawBaseUrl = import.meta.env.VITE_API_URL?.trim() || '/api'
export const API_BASE_URL = rawBaseUrl.replace(/\/$/, '')
const TOKEN_KEY = 'sicad.access_token'

export class ApiError extends Error {
  readonly status: number
  readonly problem?: ProblemDetails

  constructor(status: number, message: string, problem?: ProblemDetails) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.problem = problem
  }
}

export function getAccessToken(): string | null {
  return sessionStorage.getItem(TOKEN_KEY)
}

export function setAccessToken(token: string): void {
  sessionStorage.setItem(TOKEN_KEY, token)
}

export function clearAccessToken(): void {
  sessionStorage.removeItem(TOKEN_KEY)
}

function createUrl(path: string, query?: ApiQuery): string {
  const normalizedPath = path.startsWith('/') ? path : `/${path}`
  const url = `${API_BASE_URL}${normalizedPath}`
  if (!query) return url

  const params = new URLSearchParams()
  Object.entries(query).forEach(([key, value]) => {
    if (value !== undefined && value !== '') params.set(key, String(value))
  })
  const serialized = params.toString()
  return serialized ? `${url}?${serialized}` : url
}

function connectionError(): ApiError {
  return new ApiError(
    0,
    'No se pudo conectar con el servidor. Comprueba tu conexión e inténtalo nuevamente.',
  )
}

function handleUnauthorized(response: Response): void {
  if (response.status !== 401) return
  clearAccessToken()
  window.dispatchEvent(new CustomEvent('sicad:unauthorized'))
}

export function isAbortError(reason: unknown): boolean {
  return typeof reason === 'object' && reason !== null && 'name' in reason
    && reason.name === 'AbortError'
}

async function parseError(response: Response): Promise<ApiError> {
  let problem: ProblemDetails | undefined
  try {
    problem = (await response.json()) as ProblemDetails
  } catch {
    // An empty/non-JSON error body is valid; status text remains the fallback.
  }

  const validationMessage = problem?.errors
    ? Object.values(problem.errors).flat().join(' ')
    : undefined
  const message =
    validationMessage ||
    problem?.detail ||
    problem?.title ||
    response.statusText ||
    'No fue posible completar la solicitud.'
  return new ApiError(response.status, message, problem)
}

export async function apiRequest<T>(
  path: string,
  init: RequestInit = {},
  query?: ApiQuery,
): Promise<T> {
  const token = getAccessToken()
  const headers = new Headers(init.headers)
  headers.set('Accept', 'application/json')
  if (init.body && !(init.body instanceof FormData)) {
    headers.set('Content-Type', 'application/json')
  }
  if (token) headers.set('Authorization', `Bearer ${token}`)

  let response: Response
  try {
    response = await fetch(createUrl(path, query), { ...init, headers })
  } catch (reason) {
    if (isAbortError(reason)) throw reason
    throw connectionError()
  }

  if (!response.ok) {
    handleUnauthorized(response)
    throw await parseError(response)
  }

  if (response.status === 204) return undefined as T
  const contentType = response.headers.get('content-type') ?? ''
  if (!contentType.includes('application/json')) return (await response.text()) as T
  return (await response.json()) as T
}

export function normalizePaged<T>(
  response: PagedResponse<T> | T[] | { data?: T[]; total?: number },
  page = 1,
  pageSize = 10,
): PagedResponse<T> {
  if (Array.isArray(response)) {
    return {
      items: response,
      page,
      pageSize,
      total: response.length,
      totalPages: Math.max(1, Math.ceil(response.length / pageSize)),
    }
  }

  if ('items' in response && Array.isArray(response.items)) {
    return {
      items: response.items,
      page: Number(response.page) || page,
      pageSize: Number(response.pageSize) || pageSize,
      total: Number(response.total) || 0,
      totalPages: Math.max(1, Number(response.totalPages) || 1),
    }
  }

  const items = 'data' in response && Array.isArray(response.data) ? response.data : []
  const total = typeof response.total === 'number' ? response.total : items.length
  return {
    items,
    page,
    pageSize,
    total,
    totalPages: Math.max(1, Math.ceil(total / pageSize)),
  }
}

export const api = {
  get: <T>(path: string, query?: ApiQuery, signal?: AbortSignal) =>
    apiRequest<T>(path, { signal }, query),
  post: <T>(path: string, body?: unknown) =>
    apiRequest<T>(path, {
      method: 'POST',
      body: body === undefined ? undefined : JSON.stringify(body),
    }),
  put: <T>(path: string, body: unknown) =>
    apiRequest<T>(path, { method: 'PUT', body: JSON.stringify(body) }),
  patch: <T>(path: string, body: unknown) =>
    apiRequest<T>(path, { method: 'PATCH', body: JSON.stringify(body) }),
  delete: <T>(path: string) => apiRequest<T>(path, { method: 'DELETE' }),
  download: async (path: string, filename: string, query?: ApiQuery) => {
    const token = getAccessToken()
    let response: Response
    try {
      response = await fetch(createUrl(path, query), {
        headers: token ? { Authorization: `Bearer ${token}` } : {},
      })
    } catch {
      throw connectionError()
    }
    if (!response.ok) {
      handleUnauthorized(response)
      throw await parseError(response)
    }
    let blob: Blob
    try {
      blob = await response.blob()
    } catch {
      throw connectionError()
    }
    const objectUrl = URL.createObjectURL(blob)
    const anchor = document.createElement('a')
    anchor.href = objectUrl
    anchor.download = filename
    document.body.append(anchor)
    anchor.click()
    anchor.remove()
    URL.revokeObjectURL(objectUrl)
  },
}

export function normalizeSession(response: LoginResponse | UserSession): UserSession {
  const raw = ('usuario' in response && response.usuario) ||
    ('user' in response && response.user) || response
  const source = raw as Partial<UserSession> & Record<string, unknown>
  const role = String(source.rol ?? source.role ?? 'Docente')
  return {
    id: String(source.id ?? source.idUsuario ?? ''),
    username: String(source.username ?? source.email ?? 'usuario'),
    email: String(source.email ?? ''),
    rol: (['Administrador', 'Supervisor', 'Docente'].includes(role)
      ? role
      : 'Docente') as UserSession['rol'],
    activo: Boolean(source.activo ?? true),
    ultimoAcceso: source.ultimoAcceso ? String(source.ultimoAcceso) : undefined,
    docenteId: source.docenteId ? String(source.docenteId) : undefined,
    docente: source.docente ? String(source.docente) : undefined,
  }
}
