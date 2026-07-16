# Documentación de SICAD

| Documento | Contenido |
|---|---|
| [Arquitectura](ARQUITECTURA.md) | Componentes, flujo, persistencia y decisiones técnicas. |
| [Modelo funcional](MODELO_FUNCIONAL.md) | Entidades, relaciones, estados y reglas académicas. |
| [Instalación](INSTALACION.md) | Docker, ejecución local, pruebas y solución de problemas. |
| [API y roles](API_Y_ROLES.md) | Contrato HTTP, endpoints y matriz de autorización. |
| [Seguridad](SEGURIDAD.md) | Controles, secretos, credencial histórica y checklist. |
| [Despliegue](DESPLIEGUE.md) | Producción, migraciones, salud, backups y reversión. |

La especificación ejecutable de la API se publica en `/openapi/v1.json` cuando `ASPNETCORE_ENVIRONMENT=Development`. Si el código y un ejemplo escrito difieren, OpenAPI y las pruebas del commit actual son la referencia técnica; las reglas funcionales deben corregirse en ambos lugares mediante el mismo cambio.
