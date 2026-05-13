# RepApp - Estado del Proyecto

Ultima actualizacion: Mayo 2026

---

## Resumen

RepApp es un sistema de gestion de Hojas de Ruta para tecnicos de servicio tecnico.
Backend ASP.NET Core + PostgreSQL. PWA Mobile con sincronizacion contra el servidor,
cache en IndexedDB y soporte de modo offline (lectura).

---

## Estado por Fase

| Fase | Descripcion | Estado |
|------|-------------|--------|
| 1 | Backend Foundation | COMPLETO |
| 2 | Backend Authentication | COMPLETO |
| 3 | Backend Hoja de Ruta Management | COMPLETO |
| 4 | PWA Mobile | EN PROGRESO |
| 5 | PWA Desktop - Administration Interface | PENDIENTE |
| 6 | Cloud Infrastructure (Render) | PENDIENTE |

---

## Fase 4 - PWA Mobile

### Implementado y funcional

- Autenticacion JWT (login, refresh token, logout) con tokens persistidos en IndexedDB
- Pantalla de Hojas de Ruta con navegacion por fecha
- Pantalla de Configuracion (modo local/remoto, test de conexion, guardado en IndexedDB)
- Sincronizacion con el servidor:
  - Carga desde IndexedDB al iniciar (datos inmediatos sin esperar red)
  - Fetch en background con filtro de fecha (hoy +/- 7 dias)
  - Deteccion de cold start de Render (banner "Recuperando conexion con el servidor")
  - Backoff exponencial: 1s -> 2s -> 4s -> 8s -> 60s (cap), maximo 10 reintentos
  - Deteccion de conflictos campo a campo (servidor siempre gana)
  - Persistencia en IndexedDB (schema v3)
  - Limpieza automatica de hojas fuera del rango +/- 7 dias en cada sync exitoso
  - Banners de estado: sincronizando, warming up, datos locales, sync exitoso, error, reintentos agotados
  - Reintento manual desde UI
  - Reset automatico del endpoint al guardar configuracion

### Gaps conocidos (no criticos)

- No hay timeout en requests HTTP (requests pueden quedar colgados indefinidamente)
- No hay coordinacion entre multiples tabs del browser
- No hay limpieza de IndexedDB al hacer logout
- La app es de solo lectura respecto al servidor (no hay push phase)
- Los tests unitarios y de propiedades estan desactualizados respecto a la arquitectura actual

---

## Backend - Informacion Tecnica

### Stack
- ASP.NET Core .NET 6
- PostgreSQL 12+
- Entity Framework Core
- JWT con refresh tokens (bcrypt para passwords)

### Proyectos en la solucion
- `RepApp.Domain` - Entidades, value objects, excepciones
- `RepApp.Application` - Casos de uso, DTOs, interfaces
- `RepApp.Infrastructure` - DbContexts, repositorios, servicios
- `RepApp.API` - Controllers, middleware, Program.cs

### Bases de datos
- `repapp_master_*` - Instalaciones, backup logs
- `repapp_security_*` - Usuarios, roles, refresh tokens
- `repapp_negocio_*` - Hojas de ruta, servicios

### Puertos de desarrollo
- HTTP: http://localhost:5282
- HTTPS: https://localhost:7221

### Endpoints implementados
- GET  /api/health
- POST /api/v1/auth/login
- POST /api/v1/auth/refresh
- POST /api/v1/auth/logout
- GET  /api/v1/roles
- GET  /api/v1/usuarios
- POST /api/v1/usuarios
- PUT  /api/v1/usuarios/{id}
- GET  /api/v1/hojas-ruta?tecnicoId=&fechaDesde=&fechaHasta=
- POST /api/v1/hojas-ruta
- PUT  /api/v1/hojas-ruta/{id}
- PUT  /api/v1/hojas-ruta/{id}/asignar

### Middleware activo
- JwtAuthenticationMiddleware
- RoleAuthorizationAttribute
- RateLimitingMiddleware (5 intentos/min en endpoints de auth)
- ApiVersionMiddleware
- ClientVersionValidationMiddleware
- GlobalExceptionHandlingMiddleware

### Notas conocidas
- Hay 3 roles en la BD en lugar de 2 por un problema de encoding en una migracion anterior. No es critico.
- Las migraciones se ejecutan automaticamente al iniciar el servidor.
- En modo Development se ignora el redirect HTTPS.

---

## Como levantar el backend

1. Asegurarse de tener PostgreSQL corriendo
2. Copiar `run-api-server.example.ps1` como `run-api-server.ps1` y completar credenciales
3. Ejecutar: `.\run-api-server.ps1`
4. Verificar con: `powershell -ExecutionPolicy Bypass -File test-backend-api-complete.ps1`

## Como levantar la PWA Mobile

```bash
cd RepApp.PWAMobile
npm install
npm run build
npm run preview -- --host
```

Luego en la app ir a Configuracion y ajustar el endpoint segun el entorno.

---

## Proximas tareas sugeridas

- Fase 4 (continuar): agregar timeout en requests HTTP, push phase para cambios locales
- Fase 5: PWA Desktop (interfaz de administracion)
- Fase 6: Deploy en Render, configurar variables de entorno de produccion
