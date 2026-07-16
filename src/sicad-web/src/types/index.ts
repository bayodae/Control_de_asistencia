export type Role = 'Administrador' | 'Supervisor' | 'Docente'

export interface UserSession {
  id: string
  username: string
  email: string
  rol: Role
  activo: boolean
  ultimoAcceso?: string
  docenteId?: string
  docente?: string
}

export interface LoginResponse {
  token?: string
  accessToken?: string
  usuario?: Partial<UserSession> & Record<string, unknown>
  user?: Partial<UserSession> & Record<string, unknown>
  expiresAt?: string
}

export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  errors?: Record<string, string[]>
}

export interface PagedResponse<T> {
  items: T[]
  page: number
  pageSize: number
  total: number
  totalPages: number
}

export type EntityRecord = Record<string, unknown>

export interface Docente extends EntityRecord {
  id: string
  codigo: string
  dni: string
  nombres: string
  apellidos: string
  nombreCompleto: string
  correo: string
  telefono: string
  categoria: string
  especialidad: string
  activo: boolean
}

export interface Curso extends EntityRecord {
  id: string
  codigo: string
  nombre: string
  semestre: number
  creditos: number
  horas: number
  activo: boolean
}

export interface Aula extends EntityRecord {
  id: string
  codigo: string
  tipo: string
  capacidad: number
  activo: boolean
}

export interface Grupo extends EntityRecord {
  id: string
  cursoId: string
  cursoCodigo: string
  curso: string
  nombre: string
  activo: boolean
}

export interface Seccion extends EntityRecord {
  id: string
  grupoId: string
  grupo: string
  cursoId: string
  curso: string
  docenteId: string
  docente: string
  aulaId: string
  aula: string
  tipo: string
  dia: string
  horaInicio: string
  horaFin: string
  activo: boolean
}

export interface Usuario extends EntityRecord {
  id: string
  username: string
  email: string
  docenteId?: string
  docente?: string
  rol: Role
  activo: boolean
  ultimoAcceso?: string
}

export interface Asistencia extends EntityRecord {
  id: string
  horarioId: string
  curso: string
  docente: string
  fecha: string
  horaEntrada?: string
  horaSalida?: string
  origen: 'Manual' | 'Dispositivo' | 'Importacion'
  estado: string
  observacion?: string
}

export interface Alerta extends EntityRecord {
  id: string
  mensaje: string
  tipo: string
  nivel: string
  createdAt: string
  leida: boolean
  usuario?: string
}

export interface ApiQuery {
  search?: string
  page?: number
  pageSize?: number
  activo?: boolean | ''
  [key: string]: string | number | boolean | undefined
}

export type FormValue = string | number | boolean
export type FormValues = Record<string, FormValue>
