# Despliegue y operación

## Alcance de Docker Compose

`docker-compose.yml` integra PostgreSQL, API y web para desarrollo o demostración en una sola máquina. Publica los puertos únicamente en `127.0.0.1`, conserva PostgreSQL en un volumen y espera su health check antes de iniciar la API.

No es una topología productiva por sí sola. En producción se recomienda:

- base PostgreSQL administrada o aislada, sin puerto público;
- imágenes construidas por CI y almacenadas en un registro privado;
- proxy o ingress con TLS;
- secretos suministrados por el entorno;
- API y web como servicios independientes;
- logs, métricas, alertas y copias de seguridad fuera de los contenedores.

## Artefactos

El pipeline produce dos artefactos:

| Artefacto | Contenido |
|---|---|
| `api` | resultado de `dotnet publish` en Release |
| `web` | archivos estáticos generados por Vite en `dist` |

Antes de promoverlos, el pipeline ejecuta análisis básico de secretos, validación de Compose, compilación,
lint y pruebas automatizadas. También comprueba que el modelo EF no tenga cambios sin migración y construye
las imágenes de API y web. Finalmente levanta un proyecto Compose efímero con una base limpia, aplica las
migraciones, espera los health checks, valida la configuración Nginx e inicia sesión a través del proxy
web. Con el JWT obtenido consulta además las rutas protegidas principales para detectar errores de traducción
SQL que una base de pruebas en memoria no reproduce. El job elimina contenedores, red, volumen e imágenes
locales aunque falle una comprobación.

## Variables productivas

| Variable | Requisito |
|---|---|
| `ConnectionStrings__DefaultConnection` | Cadena cifrada en tránsito hacia PostgreSQL; usuario de mínimo privilegio. |
| `Jwt__Key` | Secreto aleatorio de alta entropía, distinto por entorno. |
| `Jwt__Issuer` / `Jwt__Audience` | Valores estables y exclusivos del entorno. |
| `Cors__AllowedOrigins__0...n` | URLs HTTPS exactas de los clientes autorizados. |
| `Proxy__KnownProxies__0...n` / `Proxy__KnownNetworks__0...n` | Proxies o rangos CIDR exactos autorizados para enviar encabezados reenviados. |
| `AllowedHosts` | Hosts públicos permitidos, separados por `;`; incluya `127.0.0.1` para el health check interno de la imagen. No escriba puertos. |
| `ASPNETCORE_ENVIRONMENT` | `Production`. |
| `Database__ApplyMigrations` | Definir según la estrategia de migración descrita abajo. |

No mantenga `Seed__Admin*` en el servicio después de provisionar el primer administrador.

Confíe únicamente en la IP o red real del ingress. Si no se configura el proxy conocido, ASP.NET Core ignora
los encabezados reenviados; si se confía un rango demasiado amplio, un cliente podría falsificarlos. Esto
afecta especialmente al límite de intentos de login por IP.

La imagen de la API comprueba `http://127.0.0.1:8080/health/ready`. Por eso una configuración productiva
restrictiva debe conservar el host público y `127.0.0.1`, por ejemplo
`AllowedHosts=www.sicad.example;127.0.0.1`. El valor local documentado por `.env.example` incluye además
`localhost` para las comprobaciones manuales.

## Origen público de web y API

La imagen Nginx incluida aplica `connect-src 'self'`: el despliegue soportado publica la SPA y `/api` bajo el
mismo origen público, aunque internamente web y API sean servicios distintos. Configure el ingress para
enrutar `/` a web y `/api` a la API. Si se necesita una API en otro origen, reconstruya la CSP con ese origen
HTTPS exacto y ajuste también CORS; no abra `connect-src` a todos los destinos HTTPS.

## Estrategia de base de datos

1. Crear una copia de seguridad consistente.
2. Probar la migración con una copia o entorno de ensayo.
3. Revisar el SQL de la migración y el espacio disponible.
4. Detener escrituras si la migración no es compatible con la versión anterior.
5. Aplicar la migración una sola vez.
6. Desplegar la API y ejecutar comprobaciones de disponibilidad.
7. Conservar un plan de restauración; una migración hacia atrás no sustituye un backup.

La API aplica migraciones al iniciar solamente cuando `Database__ApplyMigrations=true`. La aplicación usa
`false` por defecto; `docker-compose.yml` lo habilita de forma explícita para el entorno local. En un entorno
con varias réplicas, manténgalo desactivado y ejecute una tarea única de migración durante el despliegue para
evitar carreras.

La creación inicial de roles y administrador también debe ejecutarse una sola vez: arranque una tarea o una
única réplica con las variables de seed, compruebe el acceso, retire esas variables y recién después escale la
API. No inicie varias réplicas simultáneas contra una base todavía vacía.

## Política de integración en Azure Repos

El `trigger` YAML valida los pushes, pero Azure Repos no convierte un bloque `pr` del YAML en una puerta de
merge. Configure en el proyecto una política obligatoria **Build validation** para `main` y `develop`, asociada
a `azure-pipelines.yml`, con nueva validación cuando cambie el commit del pull request. Esta política es estado
externo al repositorio y debe confirmarla un administrador de Azure DevOps.

## Comprobaciones de salud

| Ruta | Uso |
|---|---|
| `/health/live` | El proceso está vivo; no debe depender de servicios externos. |
| `/health/ready` | La instancia puede atender tráfico y alcanza PostgreSQL. |
| `/health` de la imagen web | Nginx está sirviendo contenido. |

El balanceador debe retirar una réplica cuando falle `ready`, pero reiniciarla solo con base en `live`. No exponga OpenAPI públicamente salvo que exista una necesidad y control de acceso definidos.

## Copias de seguridad

- Automatice backups de PostgreSQL y cifre almacenamiento y tránsito.
- Mantenga al menos una copia en una ubicación o cuenta separada.
- Defina RPO y RTO con el responsable funcional.
- Pruebe restauraciones periódicas; un backup no verificado no garantiza recuperación.
- Antes de cambios de esquema, genere una copia identificable por versión.

## Observabilidad

Como mínimo supervise:

- tasa de respuestas 4xx/5xx y latencia;
- fallos de login y bloqueos, sin registrar contraseñas;
- disponibilidad de API y PostgreSQL;
- conexiones, almacenamiento y consultas lentas;
- fallos de migración;
- volumen de logs y uso de CPU/memoria.

Use un identificador de correlación para seguir una solicitud entre proxy, API y base. La información personal y los tokens deben quedar fuera de logs y trazas.

## Reversión

Si una versión falla, retire tráfico, restaure la imagen anterior y evalúe la compatibilidad de su esquema. Si la migración fue destructiva o incompatible, restaure el backup validado. Documente el incidente y no intente revertir datos productivos con comandos improvisados.
