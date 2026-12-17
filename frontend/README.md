# Frontend — SoportePro

Aplicación Angular para operar tickets de soporte mediante la API del proyecto.

## Requisitos y ejecución

- Node.js compatible con Angular CLI 22.
- API iniciada desde la raíz del repositorio con `dotnet run --project backend/Tecnova.SupportTickets.Api`.
- En otra terminal, desde `frontend`:

  ```powershell
  npm install
  npm start
  ```

Abre `http://localhost:4200`. El proxy de desarrollo (`proxy.conf.json`) reenvía `/api` a `http://localhost:5246`. Si la API usa otro puerto, actualiza el target del proxy. Para producción, sirve la API bajo el mismo origen `/api` o configura un reverse proxy equivalente.

La URL base de la API está en `src/environments/environment.ts` y `environment.development.ts`, propiedad `apiUrl`. El desarrollo y producción usan `/api` por defecto; si despliegas en otro origen, configura la URL correspondiente y habilita CORS para ese origen.

## Funcionalidad

- Listado paginado desde el servidor con búsqueda y filtros de estado/prioridad.
- Alta de tickets con validación de título, descripción y prioridad.
- Panel de detalle con comentarios y flujo secuencial de estados.
- Mensajes diferenciados para errores 400, 404, 500 y problemas de conexión.
- El interceptor agrega el header `X-User` requerido en las operaciones de creación.

## Comandos

```powershell
npm start
npm run build
npm test
```

Consulta [`../docs/frontend-notes.md`](../docs/frontend-notes.md) para la estructura y mejoras futuras.
