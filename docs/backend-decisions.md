# Decisiones del backend

- Se separan API, Application, Domain e Infrastructure; las dependencias apuntan hacia el dominio para aislar las reglas de negocio.
- Se usa EF Core con SQL Server y migraciones para persistir tickets y comentarios; la cadena de conexión se configura fuera del código mediante `ConnectionStrings__SupportTickets`.
- `X-User` identifica al creador solo como stub del examen. Debe reemplazarse por el principal de una autenticación real antes de exponer la API.
- Los estados avanzan en orden `Open → InProgress → Resolved → Closed`; se rechazan saltos y retrocesos con `409`, y repetir el mismo estado es idempotente.
- Los errores siguen `ProblemDetails`, incluyen `traceId` y ocultan detalles internos para errores `500`.
- La paginación limita `pageSize` a 100 y permite ordenar por campos explícitos para evitar parámetros de orden arbitrarios.
- La búsqueda usa `Contains` sobre Title y Description; su sensibilidad a mayúsculas depende de la collation configurada en SQL Server.
