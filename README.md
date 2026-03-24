# RepApp Backend - Clean Architecture

Backend ASP.NET Core .NET 6 para el sistema RepApp con arquitectura offline-first.

## Estado Actual

El backend (Fase 1-3) esta completo y funcional. Incluye:

- Autenticacion JWT con refresh tokens
- Gestion de Hojas de Ruta (CRUD completo)
- Gestion de Usuarios y Roles
- Tres bases de datos PostgreSQL separadas (Master, Security, Negocio)
- Middleware: JWT auth, rate limiting, versionado de API, manejo global de errores

## Estructura del Proyecto

```
RepApp/
├── RepApp.Domain/              # Capa de Dominio (sin dependencias)
│   ├── Entities/               # Entidades del dominio
│   ├── ValueObjects/           # Objetos de valor
│   └── Exceptions/             # Excepciones de dominio
│
├── RepApp.Application/         # Capa de Aplicacion (casos de uso)
│   ├── UseCases/               # Casos de uso
│   ├── DTOs/                   # Data Transfer Objects
│   └── Interfaces/             # Contratos de repositorios
│
├── RepApp.Infrastructure/      # Capa de Infraestructura (implementaciones)
│   ├── Data/                   # DbContexts (3 bases de datos)
│   ├── Repositories/           # Implementaciones de repositorios
│   └── Services/               # Servicios (JWT, bcrypt, etc.)
│
└── RepApp.API/                 # Capa de Presentacion (API REST)
    ├── Controllers/            # Controladores REST
    └── Middleware/             # Middleware personalizado
```

## Requisitos

- .NET 6 SDK
- PostgreSQL 12+

## Configuracion

### 1. Crear las bases de datos

Crear tres bases de datos PostgreSQL:

```sql
CREATE DATABASE repapp_master_yourcompany;
CREATE DATABASE repapp_security_yourcompany;
CREATE DATABASE repapp_negocio_yourcompany;
```

### 2. Configurar variables de entorno

Copiar `run-api-server.example.ps1` como `run-api-server.ps1` y completar con los valores reales:

```powershell
Copy-Item run-api-server.example.ps1 run-api-server.ps1
# Editar run-api-server.ps1 con las credenciales reales
```

Variables requeridas:

| Variable | Descripcion |
|---|---|
| JWT_SECRET_KEY | Clave secreta JWT (minimo 32 caracteres) |
| JWT_ISSUER | Emisor del token (default: RepApp) |
| JWT_AUDIENCE | Audiencia del token (default: RepApp) |
| REPAPP_MASTER_DB_HOST | Host de la base de datos Master |
| REPAPP_MASTER_DB_PORT | Puerto (default: 5432) |
| REPAPP_MASTER_DB_NAME | Nombre de la base de datos Master |
| REPAPP_MASTER_DB_USER | Usuario de PostgreSQL |
| REPAPP_MASTER_DB_PASSWORD | Password de PostgreSQL |
| REPAPP_SECURITY_DB_* | Idem para base de datos Security |
| REPAPP_NEGOCIO_DB_* | Idem para base de datos Negocio |

### 3. Ejecutar el servidor

```powershell
.\run-api-server.ps1
```

Las migraciones se ejecutan automaticamente al iniciar. El API queda disponible en:
- HTTP: http://localhost:5282
- HTTPS: https://localhost:7221

### 4. Crear usuario administrador inicial

Usar el endpoint POST /api/v1/usuarios para crear el primer usuario administrador.
Ver la seccion de endpoints para mas detalle.

## Endpoints

### Health
- GET /api/health

### Autenticacion
- POST /api/v1/auth/login
- POST /api/v1/auth/refresh
- POST /api/v1/auth/logout

### Roles
- GET /api/v1/roles

### Usuarios (requiere rol Administrador)
- GET /api/v1/usuarios
- GET /api/v1/usuarios?rolNombre=Tecnico
- POST /api/v1/usuarios
- PUT /api/v1/usuarios/{id}

### Hojas de Ruta (requiere autenticacion)
- GET /api/v1/hojas-ruta
- POST /api/v1/hojas-ruta
- PUT /api/v1/hojas-ruta/{id}
- PUT /api/v1/hojas-ruta/{id}/asignar

## Verificacion

Para verificar que el backend funciona correctamente, copiar el script de test:

```powershell
Copy-Item test-backend-api-complete.example.ps1 test-backend-api-complete.ps1
# Ajustar baseUrl y credenciales si es necesario
.\test-backend-api-complete.ps1
```

## Proximas Fases

- Fase 4: PWA Mobile (React + TypeScript, offline-first con IndexedDB)
- Fase 5: PWA Desktop (React + TypeScript, interfaz de administracion)
- Fase 6: Infraestructura Cloud (API Gateway con Cloudflare Workers)
