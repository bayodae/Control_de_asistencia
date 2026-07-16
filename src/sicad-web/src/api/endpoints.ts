export const endpoints = {
  auth: {
    login: '/auth/login',
    me: '/auth/me',
    cambiarClave: '/auth/cambiar-clave',
  },
  dashboard: '/dashboard/resumen',
  usuarios: '/usuarios',
  usuariosOpciones: '/usuarios/opciones',
  docentes: '/docentes',
  cursos: '/cursos',
  aulas: '/aulas',
  grupos: '/grupos',
  secciones: '/secciones',
  asistencias: '/asistencias',
  alertas: '/alertas',
} as const

export type ResourceEndpoint =
  | typeof endpoints.usuarios
  | typeof endpoints.docentes
  | typeof endpoints.cursos
  | typeof endpoints.aulas
  | typeof endpoints.grupos
  | typeof endpoints.secciones
  | typeof endpoints.asistencias
  | typeof endpoints.alertas
