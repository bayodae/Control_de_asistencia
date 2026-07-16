# Instalación y desarrollo

## Requisitos

El camino recomendado para una primera ejecución es Docker Compose. También se puede trabajar con los componentes instalados localmente.

| Herramienta | Versión |
|---|---|
| .NET SDK | 10.0; `global.json` selecciona una feature band compatible |
| Node.js | 22 LTS o compatible |
| npm | Incluido con Node.js; se usa `npm ci` con el lockfile |
| PostgreSQL | 17 |
| Docker + Compose | Necesario solo para la ejecución en contenedores |

## Opción A: entorno completo con Docker

1. Crear el archivo local de configuración:

   ```powershell
   Copy-Item .env.example .env
   ```

2. Editar `.env` y reemplazar obligatoriamente:

   - `POSTGRES_PASSWORD`;
   - `JWT_KEY`, con un valor aleatorio de al menos 32 caracteres;
   - `SEED_ADMIN_EMAIL`, `SEED_ADMIN_USERNAME` y `SEED_ADMIN_PASSWORD`.

   La contraseña inicial debe tener al menos 12 caracteres e incluir mayúscula, minúscula, número y símbolo. `.env` está excluido de Git.

3. Construir y levantar los servicios:

   ```powershell
   docker compose up --build -d
   docker compose ps
   ```

4. Comprobar el resultado:

   - aplicación: `http://localhost:5173`;
   - API: `http://localhost:8080`;
   - disponibilidad: `http://localhost:8080/health/live`;
   - preparación y base de datos: `http://localhost:8080/health/ready`;
   - OpenAPI en desarrollo: `http://localhost:8080/openapi/v1.json`.

La API aplica las migraciones pendientes al iniciar y crea los roles. Si las tres variables `SEED_ADMIN_*` están completas, crea el administrador inicial solo cuando no existe. Después del primer acceso, cambie la contraseña y retire esos tres valores de cualquier configuración de despliegue persistente.

Para ver registros:

```powershell
docker compose logs -f api
docker compose logs -f web
```

`docker compose down` detiene el entorno y conserva la base. `docker compose down -v` elimina también el volumen PostgreSQL y todos sus datos; no lo ejecute salvo que desee un reinicio destructivo.

## Opción B: ejecución local

### Base de datos

Puede usar una instalación local de PostgreSQL 17 o levantar únicamente el servicio incluido:

```powershell
Copy-Item .env.example .env
# Edite primero los secretos de .env.
docker compose up -d postgres
```

### API

Configure variables en la terminal que ejecutará la API. Este ejemplo contiene marcadores; no los copie a producción:

```powershell
$env:ConnectionStrings__DefaultConnection = 'Host=localhost;Port=5432;Database=sicad;Username=sicad_app;Password=<password-local>'
$env:Jwt__Key = '<clave-aleatoria-de-32-o-mas-caracteres>'
$env:Jwt__Issuer = 'SICAD.Api'
$env:Jwt__Audience = 'SICAD.Web'
$env:Database__ApplyMigrations = 'true' # Solo para desarrollo local de una instancia.
$env:Seed__AdminEmail = '<correo-administrador>'
$env:Seed__AdminUsername = '<usuario-administrador>'
$env:Seed__AdminPassword = '<password-inicial-seguro>'
dotnet tool restore
dotnet restore SICAD.slnx
dotnet run --project src/Sicad.Api/Sicad.Api.csproj
```

El perfil local escucha en `http://localhost:8080`.

La herramienta `dotnet-ef` está fijada en `.config/dotnet-tools.json`. Para crear una migración durante el
desarrollo, mantenga configurada `ConnectionStrings__DefaultConnection` y ejecute:

```powershell
dotnet tool restore
dotnet ef migrations add NombreDelCambio `
  --project src/Sicad.Api/Sicad.Api.csproj `
  --startup-project src/Sicad.Api/Sicad.Api.csproj `
  --output-dir Data/Migrations
```

La fábrica de diseño exige siempre `ConnectionStrings__DefaultConnection`, incluso si un comando compatible
recibe además `--connection` para seleccionar la base de destino. Configure la variable antes de cualquier
comando `dotnet ef`; no se usa una base implícita. Revise siempre el SQL y haga backup antes de actualizar un
entorno con datos.

### Frontend

En otra terminal:

```powershell
Set-Location src/sicad-web
Copy-Item .env.example .env.local
npm.cmd ci
npm.cmd run dev
```

Vite escucha en `http://localhost:5173` y redirige `/api` a `http://localhost:8080`. En Linux o macOS use `npm` en lugar de `npm.cmd`.

## Compilación y pruebas

```powershell
dotnet tool restore
dotnet restore SICAD.slnx
dotnet build SICAD.slnx --configuration Release --no-restore
dotnet test SICAD.slnx --configuration Release --no-build

Set-Location src/sicad-web
npm.cmd ci
npm.cmd run lint
npm.cmd run test:coverage
npm.cmd run build
```

El pipeline ejecuta estos controles en Linux para cada cambio dirigido a `main` o `develop`.

## Problemas frecuentes

| Síntoma | Comprobación |
|---|---|
| La API termina al arrancar | Verifique `ConnectionStrings__DefaultConnection` y que `Jwt__Key` tenga al menos 32 caracteres. |
| PostgreSQL no está listo | Ejecute `docker compose ps` y revise `docker compose logs postgres`. |
| El login inicial falla | Confirme que las tres variables `SEED_ADMIN_*` estaban presentes en el primer arranque y revise el log de la API. |
| El frontend recibe HTML en una llamada API | Use `VITE_API_URL=/api` y confirme que Vite o Nginx estén redirigiendo `/api`. |
| El puerto está ocupado | Cambie `API_HOST_PORT`, `WEB_HOST_PORT` o `POSTGRES_HOST_PORT` en `.env`. |
