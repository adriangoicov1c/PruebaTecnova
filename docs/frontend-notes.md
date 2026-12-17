# Frontend — Notas de implementación

## Cómo ejecutar

Inicia la API con `dotnet run --project backend/Tecnova.SupportTickets.Api` desde la raíz. En `frontend`, ejecuta `npm install` y `npm start`; abre `http://localhost:4200`. El proxy local reenvía `/api` a `http://localhost:5246`. Ejecuta `npm run build` para validar la compilación y `npm test` para las pruebas.

## Estructura

- `src/app/core/ticket.models.ts`: contratos y tipos del dominio frontend.
- `src/app/core/tickets.service.ts`: acceso HTTP a tickets y comentarios.
- `src/app/core/user-header.interceptor.ts`: header `X-User` para operaciones que lo requieren.
- `src/app/app.ts`, `app.html`, `app.css`: pantalla responsive de listado, creación, detalle, estados y comentarios.
- `proxy.conf.json`: proxy de API usado por el servidor de desarrollo.

## Mejoras futuras

1. Reemplazar el usuario `X-User` fijo por la identidad de un proveedor de autenticación.
2. Incorporar caché invalidable para consultas y actualización optimista del estado/comentarios.
3. Añadir pruebas end-to-end con una API aislada y pruebas específicas de accesibilidad responsive.
