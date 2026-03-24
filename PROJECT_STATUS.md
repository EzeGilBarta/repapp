# PROJECT_STATUS.md
# RepApp - Estado del Proyecto

Ultima actualizacion: Marzo 2026

---

## Resumen

RepApp es un sistema de gestion de Hojas de Ruta para tecnicos de servicio tecnico.
Arquitectura offline-first con backend ASP.NET Core, PWA Mobile y PWA Desktop.

---

## Estado por Fase

| Fase | Descripcion | Estado |
|------|-------------|--------|
| 1 | Backend Foundation | COMPLETO |
| 2 | Backend Authentication | COMPLETO |
| 3 | Backend Hoja de Ruta Management | COMPLETO |
| 4 | PWA Mobile - Offline-First Foundation | PENDIENTE |
| 5 | PWA Desktop - Administration Interface | PENDIENTE |
| 6 | Cloud Infrastructure | PENDIENTE |

---

## Fase Actual: Fase 4 - PWA Mobile

La proxima tarea a implementar es la **Tarea 19** del archivo `.kiro/specs/repapp-architecture/tasks.md`.

### Proximas tareas (en orden):

- Tarea 19: Set up PWA Mobile project structure (React + TypeScript + Vite)
- Tarea 20: Implement IndexedDB schema and service
- Tarea 21: Implement API client with offline detection
- Tarea 22: Implement authentication flow in PWA Mobile
- Tarea 23: Implement Hoja de Ruta list screen
- Tarea 24: Implement synchronization service
- Tarea 25: Implement configuration screen
- Tarea 26: Implement offline resilience
- Tarea 27: Checkpoint - Ensure PWA Mobile is functional

---

## Backend - Informacion Tecnica

### Stack
- ASP.NET Core .NET 6
- PostgreSQL 12+ (3 bases de datos separadas)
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
- GET  /api/v1/hojas-ruta
- POST /api/v1/hojas-ruta
- PUT  /api/v1/hojas-ruta/{id}
- PUT  /api/v1/hojas-ruta/{id}/asignar

### Middleware activo
- JwtAuthenticationMiddleware (valida Bearer token, setea ClaimsPrincipal)
- RoleAuthorizationAttribute (control de acceso por rol)
- RateLimitingMiddleware (5 intentos/min en endpoints de auth)
- ApiVersionMiddleware (agrega header X-API-Version: 1.0.0)
- ClientVersionValidationMiddleware (valida X-Client-Version)
- GlobalExceptionHandlingMiddleware (manejo centralizado de errores)

### Notas conocidas
- Hay 3 roles en la BD en lugar de 2 ("Administrador", "Tecnico", "Tecnico") por un
  problema de encoding en una migracion anterior. No es critico para el funcionamiento.
- Las migraciones se ejecutan automaticamente al iniciar el servidor.
- En modo Development se ignora el redirect HTTPS (configurado en Program.cs).

---

## Como levantar el backend

1. Asegurarse de tener PostgreSQL corriendo
2. Copiar `run-api-server.example.ps1` como `run-api-server.ps1` y completar credenciales
3. Ejecutar: `.\run-api-server.ps1`
4. Verificar con: `powershell -ExecutionPolicy Bypass -File test-backend-api-complete.ps1`

---

## Spec del proyecto

El spec completo esta en `.kiro/specs/repapp-architecture/`:
- `requirements.md` - Requisitos funcionales y no funcionales
- `design.md` - Diseno de arquitectura
- `tasks.md` - Plan de implementacion con todas las tareas

---

## Contexto para nueva sesion de Kiro

Para continuar el desarrollo en una nueva sesion:

1. Leer este archivo para entender el estado actual
2. Leer `.kiro/specs/repapp-architecture/tasks.md` para ver las tareas pendientes
3. La proxima tarea es la **19** (PWA Mobile setup)
4. El backend esta completo y testeado - no requiere cambios salvo bugs
5. Los scripts locales (`run-api-server.ps1`, `test-backend-api-complete.ps1`) estan
   en `.gitignore` - cada desarrollador debe crearlos desde los `.example.ps1`
