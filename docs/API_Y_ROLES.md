# API y roles

## Convenciones

- Base local: `http://localhost:8080`.
- Recursos: prefijo `/api`.
- Autenticación: `Authorization: Bearer <token>`.
- Identificadores: UUID serializados como texto.
- Fechas: `YYYY-MM-DD`; horas: `HH:mm:ss`; timestamps: ISO 8601 en UTC.
- OpenAPI: `/openapi/v1.json`, disponible en el entorno `Development`.

Salvo el login y los health checks, la política predeterminada exige un usuario autenticado.

## Autenticación

### Iniciar sesión

`POST /api/auth/login`

```json
{
  "usuarioOEmail": "usuario",
  "password": "<password>"
}
```

Una respuesta correcta contiene `token`, `expiresAt` y `usuario`. Cinco intentos fallidos bloquean temporalmente la cuenta; además, el endpoint tiene limitación por IP. Credenciales incorrectas, una cuenta inexistente o una cuenta bloqueada reciben el mismo `401` genérico, sin revelar cuál condición ocurrió.

### Sesión

| Método y ruta | Uso | Acceso |
|---|---|---|
| `GET /api/auth/me` | Datos de la sesión actual | Cualquier usuario autenticado |
| `POST /api/auth/cambiar-clave` | Cambia la contraseña propia | Cualquier usuario autenticado |

Cambiar o restablecer una contraseña, desactivar una cuenta o cambiar su rol invalida los JWT emitidos previamente mediante el sello de seguridad.

## Paginación y filtros

Las colecciones aceptan:

| Parámetro | Regla |
|---|---|
| `page` | Entero de 1 a 100000; predeterminado 1. |
| `pageSize` | De 1 a 100; predeterminado 20. |
| `search` | Texto de hasta 100 caracteres. |
| `activo` | `true` o `false`, cuando aplica. |

La forma de respuesta es:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "total": 0,
  "totalPages": 0
}
```

Algunos recursos añaden filtros propios, por ejemplo `rol`, `cursoId`, `docenteId`, `aulaId`, `dia`, `desde`, `hasta`, `estado`, `leida` o `nivel`. OpenAPI enumera el contrato exacto.

## Recursos

### Usuarios

Todas las operaciones de `/api/usuarios` requieren `Administrador`.

| Método y ruta | Operación |
|---|---|
| `GET /api/usuarios` | Lista paginada. |
| `GET /api/usuarios/{id}` | Detalle. |
| `POST /api/usuarios` | Alta y asignación de un único rol. |
| `PUT /api/usuarios/{id}` | Actualización de cuenta, rol y vínculo docente. |
| `PATCH /api/usuarios/{id}/estado` | Activación o desactivación. |
| `POST /api/usuarios/{id}/reset-password` | Reinicio administrativo de contraseña. |
| `DELETE /api/usuarios/{id}` | Baja lógica. |

No se permite eliminar o desactivar la propia cuenta administrativa ni dejar el sistema sin un administrador activo.

`GET /api/usuarios/opciones` entrega a Administrador y Supervisor una lista paginada y reducida
(`id`, `username` y vínculo docente) para seleccionar destinatarios de alertas; no expone correo ni rol.

### Catálogos académicos

Los datos personales de `/api/docentes` solo pueden ser consultados por Administrador o Supervisor.
Los catálogos no sensibles `/api/cursos`, `/api/aulas` y `/api/grupos` sí pueden ser consultados por
cualquier usuario autenticado. Las mutaciones de los cuatro recursos requieren gestión académica.

| Método y ruta | Operación | Acceso |
|---|---|---|
| `GET /api/docentes[/{id}]` | Lista o detalle con datos personales | Administrador o Supervisor |
| `GET /api/{cursos,aulas,grupos}[/{id}]` | Lista o detalle | Todos los roles autenticados |
| `POST /api/{recurso}` | Alta | Administrador o Supervisor |
| `PUT /api/{recurso}/{id}` | Edición | Administrador o Supervisor |
| `PATCH /api/{recurso}/{id}/estado` | Cambio de estado | Administrador o Supervisor |
| `DELETE /api/{recurso}/{id}` | Baja lógica | Administrador o Supervisor |

### Secciones y horarios

El recurso HTTP se llama `/api/secciones`; cada elemento representa un horario que vincula grupo, docente, aula, tipo, día y rango de horas.

| Método y ruta | Operación | Acceso |
|---|---|---|
| `GET /api/secciones` | Consulta y filtros de horarios | Todos; Docente solo los propios |
| `GET /api/secciones/{id}` | Detalle | Todos; Docente solo los propios |
| `GET /api/secciones/export` | Exportación CSV filtrada | Todos; Docente solo los propios |
| `POST /api/secciones` | Alta con validación de cruces | Administrador o Supervisor |
| `PUT /api/secciones/{id}` | Edición con validación de cruces | Administrador o Supervisor |
| `PATCH /api/secciones/{id}/estado` | Activación o desactivación | Administrador o Supervisor |
| `DELETE /api/secciones/{id}` | Baja lógica | Administrador o Supervisor |

Los valores de `dia` son `Lunes`, `Martes`, `Miercoles`, `Jueves`, `Viernes`, `Sabado` y `Domingo`. Los tipos aceptados son teoría, práctica o laboratorio según el contrato OpenAPI.

### Asistencias

Para un `Docente`, la API limita consultas y cambios a secciones vinculadas con su perfil. Administrador y Supervisor pueden operar todas.

| Método y ruta | Operación | Acceso |
|---|---|---|
| `GET /api/asistencias` | Lista con filtros de fecha, docente, sección y estado | Los tres roles, con alcance docente |
| `GET /api/asistencias/{id}` | Detalle | Los tres roles, con alcance docente |
| `POST /api/asistencias` | Registro | Los tres roles, con alcance docente |
| `PUT /api/asistencias/{id}` | Edición | Los tres roles, con alcance docente |
| `DELETE /api/asistencias/{id}` | Baja lógica | Los tres roles, con alcance docente |

El CRUD interactivo solo admite origen `Manual`; `Dispositivo` e `Importacion` quedan reservados para
integraciones futuras con endpoints y credenciales propios. No se admite una fecha futura y la fecha debe
coincidir con el día semanal de la sección.

### Alertas

| Método y ruta | Operación | Acceso |
|---|---|---|
| `GET /api/alertas` | Lista autorizada | Todos; Docente solo las asignadas a su cuenta |
| `GET /api/alertas/{id}` | Detalle autorizado | Todos; Docente solo las asignadas a su cuenta |
| `PATCH /api/alertas/{id}/leida` | Cambia el estado de lectura | Todos dentro de su alcance |
| `POST /api/alertas` | Crea una alerta | Administrador o Supervisor |
| `PUT /api/alertas/{id}` | Edita una alerta | Administrador o Supervisor |
| `DELETE /api/alertas/{id}` | Baja lógica | Administrador o Supervisor |

Una alerta sin `usuarioId` es global para la gestión y solo la consultan Administrador o Supervisor. El
modelo actual mantiene un único estado `leida`; por eso no se publica una alerta global a docentes como si
tuviera lectura independiente por persona.

### Dashboard

`GET /api/dashboard/resumen` está disponible para los tres roles. Para Docente, cursos, horarios,
asistencias y alertas se limitan a su propio perfil; Administrador y Supervisor reciben el resumen global.

## Matriz de autorización

| Capacidad | Administrador | Supervisor | Docente |
|---|:---:|:---:|:---:|
| Perfil y cambio de contraseña propios | Sí | Sí | Sí |
| Administrar usuarios y roles | Sí | No | No |
| Consultar catálogos y horarios | Sí | Sí | Sí |
| Modificar catálogos y horarios | Sí | Sí | No |
| Registrar o consultar asistencia autorizada | Sí | Sí | Sí, limitada a su perfil |
| Gestionar alertas globales | Sí | Sí | No |

## Errores

Los errores usan `application/problem+json` e incluyen `traceId`. Una validación puede añadir `errors` por campo.

| Estado | Significado |
|---|---|
| `400` | Contrato o regla de validación inválida. |
| `401` | Token ausente, inválido, expirado o revocado; el login también lo usa de forma genérica para credenciales incorrectas, cuenta inexistente o bloqueada. |
| `403` | Cuenta autenticada sin la política necesaria. |
| `404` | Recurso inexistente o dado de baja. |
| `409` | Duplicado, cruce de horario o restricción de integridad. |
| `429` | Límite de solicitudes excedido. |
| `500` | Error no previsto, sin exposición de detalles internos. |

Ejemplo:

```json
{
  "title": "Conflicto",
  "status": 409,
  "detail": "Existe un cruce con otro horario activo.",
  "traceId": "..."
}
```

## Salud

| Ruta | Autenticación | Propósito |
|---|---|---|
| `GET /health/live` | No | Estado del proceso. |
| `GET /health/ready` | No | Preparación, incluida la conexión PostgreSQL. |
