# Seguridad

## Principios aplicados

- Los endpoints de negocio requieren autenticación; las políticas de la API determinan qué rol puede operar cada recurso.
- Las contraseñas se procesan con ASP.NET Core Identity. Nunca se almacenan ni registran en texto claro y no se usa SHA-256 directo.
- Los tokens JWT validan firma, emisor, audiencia y expiración. La API vuelve a comprobar que la cuenta exista y esté activa.
- La configuración sensible llega por variables de entorno o por el almacén de secretos del entorno.
- CORS usa una lista explícita de orígenes; no se combina un origen comodín con credenciales.
- La base de datos refuerza unicidad, rangos y relaciones. Las bajas son lógicas y las relaciones históricas restringen el borrado.
- Los errores públicos usan respuestas controladas y no deben revelar cadenas de conexión, trazas ni datos internos.

## Secretos

No se deben versionar:

- contraseñas de PostgreSQL;
- `Jwt__Key`;
- credenciales del administrador inicial;
- certificados o claves privadas;
- archivos `.env` o configuraciones locales.

`.env.example` solo contiene marcadores conocidos para desarrollo. Copiarlo sin reemplazar los valores no es una configuración segura. En producción use Azure Key Vault, secretos de Kubernetes o el mecanismo equivalente de la plataforma y otorgue acceso únicamente a la identidad de la aplicación.

La clave JWT debe tener alta entropía, ser distinta por entorno y rotarse con un procedimiento que contemple la vigencia de tokens ya emitidos. Las credenciales del seed se usan solo para crear la primera cuenta; cámbielas al acceder y elimínelas de la configuración después de provisionar el entorno.

## Autenticación y sesiones

- Contraseña nueva: mínimo 12 caracteres y los requisitos configurados de Identity.
- El login tiene una respuesta genérica para no revelar si una cuenta existe.
- Una cuenta inactiva o dada de baja no puede autenticarse.
- El token se conserva en `sessionStorage`, por lo que se elimina al cerrar la pestaña; sigue siendo imprescindible prevenir XSS.
- La API no debe escribir el JWT, contraseñas ni encabezados `Authorization` en logs.
- Los endpoints de cambio y reinicio de contraseña deben invalidar las sesiones anteriores mediante el sello de seguridad de Identity.

Para producción, la SPA y la API deben publicarse bajo HTTPS. Configure además CSP, HSTS, `X-Content-Type-Options`, una política de `Referrer-Policy` y cookies seguras si en el futuro se adopta autenticación basada en cookie.

## Roles y mínimo privilegio

`Administrador`, `Supervisor` y `Docente` son los únicos roles admitidos. El acceso efectivo se documenta en [API y roles](API_Y_ROLES.md). Las operaciones administrativas nunca deben confiar en el rol enviado por el cliente: el rol se obtiene de la identidad autenticada.

La cuenta PostgreSQL de la aplicación debe limitarse a su propia base y esquema. No use el superusuario `postgres` en la cadena de conexión de la API.

## Credencial histórica expuesta

Una credencial que haya aparecido en cualquier rama o commit debe considerarse comprometida aunque se quite del archivo actual. La remediación operativa es:

1. crear o rotar inmediatamente la contraseña en PostgreSQL;
2. revocar sesiones o conexiones anteriores;
3. revisar logs de acceso durante el periodo de exposición;
4. actualizar el secreto en los entornos autorizados;
5. comprobar que la aplicación usa la nueva credencial;
6. decidir con el equipo si se reescribirá el historial Git y coordinar el nuevo clone de todos los colaboradores.

Este repositorio no reescribe el historial automáticamente. La rotación del servidor y cualquier limpieza histórica son acciones separadas que requieren acceso y autorización del propietario.

## Verificación antes de publicar

- [ ] No hay secretos reales en archivos, historial reciente ni artefactos.
- [ ] Las credenciales expuestas se rotaron en el proveedor.
- [ ] HTTPS y HSTS están habilitados en el punto de entrada.
- [ ] CORS contiene solo los dominios productivos.
- [ ] No quedan credenciales de seed en la configuración.
- [ ] La base tiene copias de seguridad cifradas y se probó una restauración.
- [ ] Los logs omiten datos sensibles y tienen retención definida.
- [ ] Dependencias, imágenes y SDK están actualizados dentro de las versiones soportadas.
- [ ] Las pruebas de autorización cubren cada rol y cada operación crítica.
- [ ] Existe una vía privada para comunicar vulnerabilidades.
