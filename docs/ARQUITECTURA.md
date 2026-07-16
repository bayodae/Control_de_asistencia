# Arquitectura de SICAD

## Objetivo

SICAD es una aplicación web para administrar usuarios, docentes, cursos, aulas, grupos, horarios, asistencias y alertas académicas. La solución separa la interfaz, la API y la persistencia para que cada componente pueda probarse y desplegarse de forma independiente.

## Vista lógica

```mermaid
flowchart LR
    U[Usuario] -->|HTTPS| W[React + TypeScript]
    W -->|JSON /api| A[ASP.NET Core 10]
    A --> I[Identity + JWT]
    A --> E[Reglas académicas]
    I --> P[(PostgreSQL 17)]
    E --> P
```

| Componente | Responsabilidad | Tecnología |
|---|---|---|
| `src/sicad-web` | Navegación, formularios, validación de interfaz y consumo de la API | React, TypeScript y Vite |
| `src/Sicad.Api` | Autenticación, autorización, validación, reglas de negocio y contrato HTTP | ASP.NET Core 10 |
| Esquema `sicad` | Identidad, catálogo académico, horarios, asistencia y alertas | PostgreSQL y Entity Framework Core |
| Nginx | Sirve la SPA y enruta `/api` hacia el backend en la imagen web | Nginx Alpine |

## Flujo de una solicitud

1. El usuario inicia sesión mediante `POST /api/auth/login`.
2. La API verifica la contraseña con ASP.NET Core Identity y entrega un JWT de vida limitada.
3. La SPA conserva el token durante la pestaña activa y lo envía como `Authorization: Bearer <token>`.
4. La API valida emisor, audiencia, firma, expiración, usuario activo, rol y política requerida.
5. El endpoint valida el contrato, ejecuta las reglas académicas y persiste mediante EF Core.
6. Los errores HTTP usan `ProblemDetails`; las listas devuelven un resultado paginado.

## Persistencia e integridad

- Las claves de negocio —DNI, códigos, correo y grupo por curso— están respaldadas por índices únicos.
- Los rangos importantes también están protegidos por restricciones de base de datos.
- Las relaciones históricas usan `DeleteBehavior.Restrict`; no se borran en cascada horarios ni asistencias.
- Las entidades operativas registran creación y actualización en UTC.
- La eliminación funcional usa `DeletedAt` y filtros globales, preservando el historial.
- Una asistencia es única por horario y fecha.
- La API comprueba cruces de docente, aula y grupo al crear o editar horarios.

## Configuración

La configuración no sensible vive en `appsettings.json`. Los secretos y valores de entorno se inyectan con variables jerárquicas de ASP.NET Core:

```text
ConnectionStrings__DefaultConnection
Jwt__Key
Jwt__Issuer
Jwt__Audience
Seed__AdminEmail
Seed__AdminUsername
Seed__AdminPassword
Cors__AllowedOrigins__0
```

`.env.example` documenta los valores usados por Docker Compose; `.env` está excluido de Git. En producción los secretos deben proceder del almacén seguro de la plataforma, no de archivos del repositorio ni de la imagen.

## Decisiones y límites

- PostgreSQL es la fuente de verdad. La SPA no contiene reglas de autorización ni datos confiables.
- La API es sin estado; un balanceador puede ejecutar varias réplicas si todas comparten la base de datos y la clave JWT administrada.
- El frontend usa `/api` por defecto. En desarrollo Vite lo redirige a la API; en contenedor lo hace Nginx.
- Docker Compose es un entorno local reproducible. El despliegue productivo requiere TLS, copias de seguridad, secretos administrados y observabilidad externa.
- No se almacenan archivos binarios de usuario en la base actual. Cualquier módulo futuro de archivos debe usar almacenamiento de objetos y análisis antimalware.

## Estructura del repositorio

```text
SICAD-UNSAAC/
├── src/Sicad.Api/       API y migraciones
├── src/sicad-web/       SPA
├── tests/               pruebas automatizadas .NET
├── docs/                documentación operativa y funcional
├── mockups/             referencias visuales
├── SICAD.slnx           solución .NET
└── docker-compose.yml   entorno local integrado
```
