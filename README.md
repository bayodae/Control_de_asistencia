# SICAD — UNSAAC

Sistema web para gestionar acceso, docentes, cursos, aulas, grupos, horarios, asistencias y alertas académicas. El repositorio integra una API ASP.NET Core, una SPA React y PostgreSQL con configuración reproducible para desarrollo.

## Estado

Esta rama contiene un MVP integrado y verificable. Incluye autenticación JWT, autorización por roles, validación e integridad de datos, interfaz responsive, pruebas automatizadas, contenedores y pipeline. Antes de un uso productivo todavía deben configurarse infraestructura, TLS, secretos administrados, backups y observabilidad según la [guía de despliegue](docs/DESPLIEGUE.md).

## Tecnologías

| Capa | Tecnología |
|---|---|
| Web | React, TypeScript y Vite |
| API | ASP.NET Core 10, Identity y Entity Framework Core |
| Datos | PostgreSQL 17 |
| Entrega | Docker Compose y Azure Pipelines |

## Inicio rápido con Docker

Requiere Docker con Compose.

```powershell
Copy-Item .env.example .env
# Edite .env y reemplace contraseñas, JWT_KEY y credenciales del primer administrador.
docker compose up --build -d
docker compose ps
```

Servicios locales:

- aplicación: `http://localhost:5173`;
- API: `http://localhost:8080`;
- estado de la API: `http://localhost:8080/health/ready`;
- OpenAPI en desarrollo: `http://localhost:8080/openapi/v1.json`.

No use los marcadores conocidos de `.env.example` fuera de un equipo local. La instalación detallada, ejecución sin Docker y solución de problemas están en [docs/INSTALACION.md](docs/INSTALACION.md).

## Desarrollo y pruebas

Backend:

```powershell
dotnet restore SICAD.slnx
dotnet build SICAD.slnx --configuration Release --no-restore
dotnet test SICAD.slnx --configuration Release --no-build
```

Frontend:

```powershell
Set-Location src/sicad-web
npm.cmd ci
npm.cmd run lint
npm.cmd run test:coverage
npm.cmd run build
```

En Linux y macOS use `npm` en lugar de `npm.cmd`. `global.json` selecciona .NET 10 y el lockfile de npm fija el árbol de dependencias.

## Estructura

```text
src/Sicad.Api/       API, dominio, persistencia y migraciones
src/sicad-web/       aplicación React
tests/               pruebas automatizadas .NET
docs/                arquitectura y guías operativas
mockups/             referencias visuales originales
SICAD.slnx           solución .NET
docker-compose.yml   entorno integrado local
azure-pipelines.yml  validación, build, tests y artefactos
```

## Roles

- `Administrador`: usuarios y gestión general.
- `Supervisor`: gestión académica.
- `Docente`: sesión y registro autorizado de asistencia.

La matriz exacta por endpoint está en [API y roles](docs/API_Y_ROLES.md). La API aplica los permisos; el frontend no se considera una frontera de seguridad.

## Configuración

La API toma secretos mediante variables de entorno:

- `ConnectionStrings__DefaultConnection`;
- `Jwt__Key`, `Jwt__Issuer` y `Jwt__Audience`;
- `Seed__AdminEmail`, `Seed__AdminUsername` y `Seed__AdminPassword` solo para el alta inicial;
- `Cors__AllowedOrigins__0...n`.

Docker Compose traduce las variables documentadas en `.env.example`. Los archivos `.env`, certificados, claves y configuraciones locales están excluidos de Git.

## Documentación

- [Índice de documentación](docs/README.md)
- [Arquitectura](docs/ARQUITECTURA.md)
- [Modelo funcional](docs/MODELO_FUNCIONAL.md)
- [Instalación](docs/INSTALACION.md)
- [API y roles](docs/API_Y_ROLES.md)
- [Seguridad](docs/SEGURIDAD.md)
- [Despliegue y operación](docs/DESPLIEGUE.md)

## Seguridad

No publique credenciales en incidencias, commits, logs o capturas. Una contraseña que apareció en una rama histórica debe rotarse en PostgreSQL aunque ya no esté en la rama actual. Consulte el procedimiento y el checklist en [docs/SEGURIDAD.md](docs/SEGURIDAD.md).

## Flujo de contribución

1. Cree una rama corta desde `develop`.
2. Mantenga el cambio acotado y añada o actualice pruebas.
3. Ejecute build, lint y tests localmente.
4. Abra un pull request hacia `develop`; no incluya `bin`, `obj`, `node_modules`, `dist`, `.env` ni secretos.
5. Integre en `main` únicamente una versión validada y desplegable.

En Azure Repos, un administrador debe configurar `azure-pipelines.yml` como política obligatoria de
**Build validation** para `main` y `develop`; los triggers de push del YAML no sustituyen esa protección.
