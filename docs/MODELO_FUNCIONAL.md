# Modelo funcional

## Alcance

SICAD centraliza el acceso de usuarios y la planificación académica. Los módulos principales son:

- autenticación y perfil;
- usuarios y roles;
- docentes;
- cursos, grupos y aulas;
- horarios sin cruces;
- registro de asistencia;
- alertas dirigidas a usuarios y alertas operativas globales para gestión.

## Roles

| Rol | Propósito |
|---|---|
| Administrador | Gestiona usuarios, roles, catálogos académicos, horarios y operación general. |
| Supervisor | Gestiona y consulta la planificación académica de acuerdo con la política asignada. |
| Docente | Consulta su sesión y participa en el registro de asistencia autorizado. |

La API decide los permisos. Ocultar una opción en el frontend mejora la experiencia, pero no constituye un control de seguridad.

## Entidades y relaciones

```mermaid
erDiagram
    USUARIO o|--o| DOCENTE : vincula
    USUARIO }o--o{ ROL : posee
    CURSO ||--o{ GRUPO : contiene
    GRUPO ||--o{ HORARIO : programa
    DOCENTE ||--o{ HORARIO : imparte
    AULA ||--o{ HORARIO : ocupa
    HORARIO ||--o{ ASISTENCIA : registra
    USUARIO ||--o{ ASISTENCIA : crea
    USUARIO o|--o{ ALERTA : recibe
```

### Usuario

Cuenta de acceso basada en ASP.NET Core Identity. Contiene username, correo, estado, último acceso, roles y un vínculo opcional —y único— con un docente. Una cuenta inactiva o eliminada no debe obtener acceso aunque conserve un JWT anterior.

### Docente

Se identifica por DNI de ocho dígitos, código institucional y correo únicos. Registra nombres, apellidos, teléfono opcional, categoría, especialidad y estado.

### Curso y grupo

El curso tiene código único, nombre, semestre, créditos, horas y estado. Un curso contiene grupos; el nombre del grupo no puede repetirse dentro del mismo curso.

### Aula

Tiene código único, tipo, capacidad positiva y estado.

### Horario

Relaciona un grupo, docente y aula con tipo de sesión, día, hora de inicio, hora de fin y estado. Los días válidos son `Lunes` a `Domingo`; la hora inicial debe preceder a la final.

### Asistencia

Registra el estado de una sesión para una fecha: `Presente`, `Ausente`, `Tardanza` o `Justificado`, con hora de entrada/salida, observación opcional, origen (`Manual`, `Dispositivo` o `Importacion`) y el usuario responsable. Solo puede existir un registro por horario y fecha.

### Alerta

Contiene tipo, nivel, mensaje, estado de lectura y destinatario opcional. Un destinatario nulo representa una
alerta global de gestión, visible para Administrador y Supervisor. Los docentes solo reciben alertas asignadas
a su cuenta porque el modelo actual no mantiene lecturas individuales de una alerta global.

## Reglas de negocio principales

1. DNI, códigos y correos normalizados no se duplican.
2. Un docente solo puede vincularse a una cuenta de usuario.
3. Solo se asignan roles conocidos: `Administrador`, `Supervisor` o `Docente`.
4. Las referencias de un horario deben existir y estar activas.
5. Dos horarios activos no pueden solaparse si comparten docente, aula o grupo.
6. La validación de cruces se ejecuta tanto al crear como al editar y excluye el propio horario editado.
7. Una asistencia debe corresponder al día del horario, no puede ser futura y no puede duplicarse para la misma fecha.
8. El CRUD de asistencia registra origen `Manual`; otros orígenes requieren una integración dedicada.
9. La eliminación es lógica; los datos históricos no desaparecen por una operación CRUD ordinaria.
10. Las operaciones con datos inexistentes devuelven `404`; duplicados o cruces devuelven `409`; contratos inválidos devuelven `400`.
11. Las listas se paginan y limitan a un máximo de 100 elementos por página.

## Estados y auditoría

`Activo` controla la disponibilidad operativa. `DeletedAt` representa una baja lógica y oculta la fila de las consultas ordinarias. `CreatedAt` y `UpdatedAt` se guardan en UTC; la interfaz puede convertirlos a la zona horaria del usuario.

La desactivación es preferible cuando se desea conservar un elemento visible para consulta. La baja lógica se reserva para elementos retirados del flujo normal. Ninguna de las dos debe eliminar asistencias u horarios históricos.
