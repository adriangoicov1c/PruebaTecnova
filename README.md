# Tecnova Support Tickets API

Implementación del primer ejercicio del examen: API REST para administrar tickets de soporte, construida con .NET 8 y SQL Server.

## Requisitos

- .NET 8 SDK
- SQL Server Express (instancia local `SQLEXPRESS`) o una instancia SQL Server configurable
- `dotnet-ef` 8.0.34 para generar y aplicar migraciones

La solución selecciona SDK 8 mediante `global.json`. Si el SDK se instaló en el perfil de usuario y `dotnet --version` no encuentra esa instalación, en PowerShell:

```powershell
$env:DOTNET_ROOT = Join-Path $env:USERPROFILE ".dotnet"
$env:PATH = "$env:DOTNET_ROOT;$env:PATH"
dotnet --version
```

## Configuración y ejecución

1. La configuración de desarrollo usa `localhost\SQLEXPRESS` con autenticación integrada de Windows. Para otra instancia, en PowerShell:

   ```powershell
   $env:ConnectionStrings__SupportTickets = "Server=localhost\SQLEXPRESS;Database=TecnovaSupportTickets;Trusted_Connection=True;TrustServerCertificate=True"
   ```

   `TrustServerCertificate=True` es solo para desarrollo local; en producción configura TLS validado y proporciona la cadena mediante secretos o variables de entorno.

2. Restaura, compila y ejecuta las pruebas:

   ```powershell
   dotnet restore Tecnova.SupportTickets.sln
   dotnet test Tecnova.SupportTickets.sln
   ```

   Las pruebas de integración HTTP están etiquetadas con `Category=Integration` y usan una base EF Core InMemory aislada, por lo que no requieren SQL Server:

   ```powershell
   dotnet test .\backend\Tecnova.SupportTickets.Tests\Tecnova.SupportTickets.Tests.csproj --filter "Category=Integration"
   ```

3. Genera el esquema de base de datos con EF Core:

   ```powershell
   dotnet tool install --global dotnet-ef --version 8.0.34
   dotnet ef database update --project backend/Tecnova.SupportTickets.Infrastructure --startup-project backend/Tecnova.SupportTickets.Api
   ```

   La migración inicial ya está incluida en `backend/Tecnova.SupportTickets.Infrastructure/Persistence/Migrations`.

4. Inicia la API:

   ```powershell
   dotnet run --project backend/Tecnova.SupportTickets.Api
   ```

   En entorno Development (el perfil normal de `dotnet run`), Swagger está disponible en `/swagger`.

## Endpoints principales

| Método | Ruta | Descripción |
|---|---|---|
| GET | `/api/tickets?status=Open&priority=High&q=login&page=1&pageSize=20&sortBy=createdAt&sortDirection=desc` | Filtra, busca, ordena y pagina tickets |
| GET | `/api/tickets/{id}` | Consulta un ticket |
| POST | `/api/tickets` | Crea un ticket |
| PUT | `/api/tickets/{id}` | Actualiza título, descripción y prioridad |
| PATCH | `/api/tickets/{id}/status` | Avanza el estado del ticket |
| GET | `/api/tickets/{id}/comments` | Lista comentarios |
| POST | `/api/tickets/{id}/comments` | Agrega un comentario |

Las operaciones de creación requieren el header `X-User`; su valor se guarda como `CreatedBy`. Es un stub para el ejercicio, no sustituye autenticación.

## Colección de Postman

Importa [`postman/Tecnova.SupportTickets.postman_collection.json`](./postman/Tecnova.SupportTickets.postman_collection.json) en Postman. Inicia la API y la base de datos siguiendo los pasos anteriores; luego ejecuta la colección en orden con **Run collection**. La colección crea un ticket, guarda su ID y lo usa para probar listado filtrado, consulta, actualización, cambio de estado y creación/listado de comentarios.

La variable `baseUrl` usa por defecto `http://localhost:5246`; puedes cambiarla desde las variables de la colección. Las solicitudes de creación incluyen `X-User` automáticamente.

Ejemplo de creación:

```http
POST /api/tickets
X-User: ana@empresa.com
Content-Type: application/json

{
  "title": "No puedo iniciar sesión",
  "description": "El portal devuelve un error al autenticarme.",
  "priority": "High"
}
```

La respuesta de error usa `ProblemDetails` y un `traceId`. Los errores de validación son `400`, los recursos inexistentes `404`, las transiciones de estado no permitidas `409` y los errores inesperados `500`.

La API admite cambios de estado `Open → InProgress → Resolved → Closed`. Repetir el estado actual no produce cambios; no se permiten saltos ni retrocesos.

## Estructura

- `backend/Tecnova.SupportTickets.Api`: controladores, OpenAPI y manejo global de errores.
- `backend/Tecnova.SupportTickets.Application`: casos de uso, contratos y abstracciones.
- `backend/Tecnova.SupportTickets.Domain`: entidades, enums y reglas del dominio.
- `backend/Tecnova.SupportTickets.Infrastructure`: EF Core, SQL Server y repositorios.
- `backend/Tecnova.SupportTickets.Tests`: pruebas unitarias de las reglas de estado.
- `docs/backend-decisions.md`: decisiones y trade-offs.
