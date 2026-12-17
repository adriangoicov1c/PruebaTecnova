# Frontend — Notas de implementación

## Cómo ejecutar

Inicia la API con `dotnet run --project backend/Tecnova.SupportTickets.Api` desde la raíz. En `frontend`, ejecuta `npm install` y `npm start`; abre `http://localhost:4200`. El proxy local reenvía `/api` a `http://localhost:5246`. La URL base se configura en `src/environments/environment.ts` (producción) y `environment.development.ts` (desarrollo), propiedad `apiUrl`. Ejecuta `npm run build` para validar la compilación y `npm test` para las pruebas.

## Estructura

- `src/app/core/`: contratos, servicio HTTP y header `X-User`.
- `src/app/features/tickets/`: componentes standalone de filtros, lista, paginación, detalle y creación.
- `src/app/shared/ticket-display.ts`: etiquetas, progresión de estados y validación compartida.
- `src/app/app.ts` y `app.html`: estado de página, coordinación de acciones y composición responsive.
- `src/app/app.css`: estilos compartidos de la pantalla.
- `src/environments/`: URL de API seleccionada según configuración Angular.
- `proxy.conf.json`: proxy de API usado por el servidor de desarrollo.

## Mejoras futuras

1. Reemplazar el usuario `X-User` fijo por la identidad de un proveedor de autenticación.
2. Incorporar caché invalidable para consultas y actualización optimista del estado/comentarios.
3. Añadir pruebas end-to-end con una API aislada y pruebas específicas de accesibilidad responsive.
