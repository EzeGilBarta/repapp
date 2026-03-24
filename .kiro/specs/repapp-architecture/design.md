# Design Document - RepApp Architecture

## Overview

RepApp es un sistema de gestión de reparaciones con arquitectura offline-first que consta de cuatro componentes principales:

1. **Backend On-Premise**: ASP.NET Core .NET 8 con PostgreSQL, siguiendo Clean Architecture
2. **PWA Mobile**: React + TypeScript con IndexedDB para técnicos de campo (offline-first)
3. **PWA Desktop**: React + TypeScript con IndexedDB para administradores (offline-capable)
4. **Cloud Infrastructure**: API Gateway en Cloudflare Workers + Agente de Conectividad para acceso remoto

El sistema está diseñado para operar completamente offline, con sincronización bidireccional eventual cuando hay conexión disponible. El MVP implementa gestión de Hojas de Ruta con autenticación persistente y arquitectura completa de conectividad remota.

### Key Design Principles

- **Offline-First**: Todas las operaciones deben funcionar sin conexión
- **UUID-Based**: Identificadores universales para evitar conflictos de sincronización
- **Clean Architecture**: Separación clara de responsabilidades en el Backend
- **Eventual Consistency**: Sincronización bidireccional con Backend como fuente de verdad
- **Security by Design**: Autenticación JWT dual-token con sesiones de larga duración
- **Zero-Config Remote Access**: Reverse tunnel mediante WebSocket sin configuración de red

## Architecture

### High-Level Architecture Diagram

```mermaid
graph TB
    subgraph "Cliente On-Premise"
        PWA_Desktop[PWA Desktop<br/>React + TS<br/>IndexedDB]
        Backend[Backend .NET 8<br/>Clean Architecture<br/>PostgreSQL]
        Agent[Agente Conectividad<br/>Reverse Tunnel]
        
        PWA_Desktop -->|HTTP localhost:5000| Backend
        Agent -->|HTTP localhost:5000| Backend
    end
    
    subgraph "Cloud Edge - Cloudflare Workers"
        Gateway[API Gateway Cloud<br/>Relay + Auth]
    end
    
    subgraph "Técnico Remoto"
        PWA_Mobile[PWA Mobile<br/>React + TS<br/>IndexedDB]
    end
    
    Agent -.->|WSS Outbound<br/>Keep-Alive| Gateway
    PWA_Mobile -->|HTTPS| Gateway
    Gateway -.->|Relay via WSS| Agent
    
    style Backend fill:#e1f5ff
    style PWA_Mobile fill:#fff4e1
    style PWA_Desktop fill:#fff4e1
    style Gateway fill:#e8f5e9
    style Agent fill:#f3e5f5
```

### Component Responsibilities

**Backend (.NET 8 + PostgreSQL)**
- Fuente de verdad final para todos los datos
- Autenticación y autorización JWT
- API REST versionada (v1)
- Lógica de negocio y validaciones
- Persistencia en PostgreSQL (3 bases de datos: Master, Security, Negocio)
- Gestión de migraciones de base de datos

**PWA Mobile (React + TypeScript)**
- Interfaz para técnicos de campo
- Operación 100% offline con IndexedDB
- Generación de UUID para entidades locales
- Sincronización bidireccional eventual
- Gestión de tokens JWT (Access + Refresh)
- Visualización y descarga de Hojas de Ruta

**PWA Desktop (React + TypeScript)**
- Interfaz para administradores
- Comunicación con Backend via localhost
- Caché de datos críticos en IndexedDB
- Creación y asignación de Hojas de Ruta
- Gestión de usuarios y técnicos

**API Gateway Cloud (Cloudflare Workers)**
- Punto único de entrada para acceso remoto
- Relay de requests entre PWA Mobile y Backend
- Validación de Access Tokens JWT
- Enrutamiento multi-tenant por tenant_id
- Sin lógica de negocio ni almacenamiento de datos

**Agente de Conectividad**
- Servicio on-premise (Windows/Linux)
- Establece reverse tunnel WSS hacia Gateway
- Proxy local: Gateway → Backend localhost
- Reconexión automática con backoff exponencial
- Keep-alive cada 30 segundos

### Clean Architecture - Backend

```mermaid
graph TB
    subgraph "API Layer"
        Controllers[Controllers<br/>Endpoints REST]
        Middleware[Middleware<br/>Auth, Errors, Logging]
    end
    
    subgraph "Application Layer"
        UseCases[Use Cases<br/>Application Logic]
        DTOs[DTOs<br/>Request/Response]
        Interfaces[Interfaces<br/>Repository Contracts]
    end
    
    subgraph "Domain Layer"
        Entities[Entities<br/>HojaDeRuta, Usuario]
        ValueObjects[Value Objects<br/>Email, UUID]
        DomainServices[Domain Services<br/>Business Rules]
    end
    
    subgraph "Infrastructure Layer"
        Repositories[Repositories<br/>PostgreSQL Access]
        Auth[Auth Services<br/>JWT Generation]
        External[External Services<br/>Email, etc]
    end
    
    Controllers --> UseCases
    UseCases --> Interfaces
    UseCases --> Entities
    Repositories -.implements.-> Interfaces
    Repositories --> Entities
    
    style Domain fill:#e1f5ff
    style Application fill:#fff4e1
    style Infrastructure fill:#f3e5f5
    style API fill:#e8f5e9
```

**Domain Layer** (Core - No dependencies)
- Entities: `Usuario`, `HojaDeRuta`
- Value Objects: `Email`, `UUID`, `Rol`
- Domain Services: Validaciones de negocio
- Domain Events: Para extensibilidad futura

**Application Layer** (Use Cases)
- `CrearHojaDeRutaUseCase`
- `AsignarTecnicoUseCase`
- `ObtenerHojasDeRutaPorTecnicoUseCase`
- `AutenticarUsuarioUseCase`
- `RefrescarTokenUseCase`
- DTOs para requests/responses
- Interfaces de repositorios

**Infrastructure Layer** (Implementaciones)
- `HojaDeRutaRepository` (PostgreSQL - Negocio DB)
- `UsuarioRepository` (PostgreSQL - Security DB)
- `RolRepository` (PostgreSQL - Security DB)
- `InstalacionRepository` (PostgreSQL - Master DB)
- `JwtTokenService`
- `PasswordHashingService` (bcrypt)
- Database Contexts (Entity Framework Core - 3 contextos separados)

**API Layer** (Presentation)
- Controllers REST
- Middleware de autenticación JWT
- Middleware de manejo de errores
- Middleware de logging
- Versionado de API (v1)

### Data Flow - Offline-First

**Scenario 1: Técnico trabaja offline**

```mermaid
sequenceDiagram
    participant T as Técnico
    participant PWA as PWA Mobile
    participant IDB as IndexedDB
    
    T->>PWA: Visualizar Hojas de Ruta
    PWA->>IDB: Query local
    IDB-->>PWA: Hojas descargadas
    PWA-->>T: Mostrar lista
    
    Note over PWA,IDB: Backend offline/sin conexión
```

**Scenario 2: Sincronización bidireccional (MVP: solo pull)**

```mermaid
sequenceDiagram
    participant PWA as PWA Mobile
    participant IDB as IndexedDB
    participant GW as API Gateway
    participant Agent as Agente
    participant BE as Backend
    
    PWA->>PWA: Detecta conexión
    PWA->>GW: GET /api/v1/hojas-ruta<br/>Header: Authorization
    GW->>GW: Valida Access Token
    GW->>Agent: Relay via WSS
    Agent->>BE: HTTP localhost:5000
    BE-->>Agent: Hojas de Ruta
    Agent-->>GW: Response
    GW-->>PWA: Hojas de Ruta
    PWA->>IDB: Actualizar local
    PWA->>PWA: Marcar SYNCED
    
    Note over PWA: Fase 2: Push de cambios locales
```

**Scenario 3: Administrador crea Hoja de Ruta**

```mermaid
sequenceDiagram
    participant A as Admin
    participant PWA as PWA Desktop
    participant BE as Backend
    participant DB as PostgreSQL
    
    A->>PWA: Crear Hoja de Ruta
    PWA->>PWA: Generar UUID
    PWA->>PWA: Validar campos
    PWA->>BE: POST /api/v1/hojas-ruta<br/>localhost:5000
    BE->>BE: Validar negocio
    BE->>DB: INSERT con UUID
    DB-->>BE: Success
    BE-->>PWA: 201 Created
    PWA-->>A: Confirmación
```

## Components and Interfaces

### Backend API Endpoints (v1)

**Authentication**
```
POST /api/v1/auth/login
Request: { email: string, password: string }
Response: { 
  accessToken: string,  // 15 min
  refreshToken: string, // 90 días
  user: { id: UUID, email: string, nombre: string, rol: string }
}

POST /api/v1/auth/refresh
Request: { refreshToken: string }
Response: { accessToken: string, refreshToken: string }

POST /api/v1/auth/logout
Request: { refreshToken: string }
Response: { success: boolean }
```

**Hojas de Ruta**
```
GET /api/v1/hojas-ruta
Query: ?tecnicoId=UUID (opcional)
Headers: Authorization: Bearer {accessToken}
Response: HojaDeRuta[]

POST /api/v1/hojas-ruta
Headers: Authorization: Bearer {accessToken}
Request: {
  id: UUID,  // Generado por cliente
  fecha: date,
  servicios: [
    {
      id: UUID,
      clienteNombre: string,
      clienteDireccion: string,
      clienteTelefono: string,
      rangoHorario: string,
      tipoEquipo: string,
      marca: string,
      modelo: string,
      enGarantia: boolean,
      defectoManifestado: string
    }
  ]
}
Response: 201 Created

PUT /api/v1/hojas-ruta/{id}
Headers: Authorization: Bearer {accessToken}
Request: {
  fecha?: date,  // Opcional - modificar fecha
  tecnicoId?: UUID | null,  // Opcional - asignar/reasignar/desasignar técnico (null = desasignar)
  serviciosAAgregar: [  // Opcional - agregar nuevos servicios
    {
      id: UUID,
      clienteNombre: string,
      clienteDireccion: string,
      clienteTelefono: string,
      rangoHorario: string,
      tipoEquipo: string,
      marca: string,
      modelo: string,
      enGarantia: boolean,
      defectoManifestado: string
    }
  ],
  serviciosAModificar: [  // Opcional - modificar servicios existentes
    {
      id: UUID,
      clienteNombre?: string,
      clienteDireccion?: string,
      clienteTelefono?: string,
      rangoHorario?: string,
      tipoEquipo?: string,
      marca?: string,
      modelo?: string,
      enGarantia?: boolean,
      defectoManifestado?: string
    }
  ],
  serviciosAEliminar: [UUID],  // Opcional - eliminar servicios por ID
  serviciosAReordenar: [  // Opcional - reordenar servicios
    {
      servicioId: UUID,
      nuevoOrden: number
    }
  ]
}
Response: 200 OK

PUT /api/v1/hojas-ruta/{id}/asignar
Headers: Authorization: Bearer {accessToken}
Request: { tecnicoId: UUID }
Response: 200 OK
```

**Usuarios**
```
GET /api/v1/usuarios
Query: ?rolNombre=Tecnico|Administrador (opcional)
Headers: Authorization: Bearer {accessToken}
Response: Usuario[]

POST /api/v1/usuarios
Headers: Authorization: Bearer {accessToken}
Request: {
  id: UUID,
  email: string,
  password: string,
  nombre: string,
  apellido: string,
  rolId: UUID  // ID del rol (Técnico o Administrador)
}
Response: 201 Created

PUT /api/v1/usuarios/{id}
Headers: Authorization: Bearer {accessToken}
Request: { nombre?, apellido?, activo? }
Response: 200 OK

GET /api/v1/roles
Headers: Authorization: Bearer {accessToken}
Response: Rol[]  // [{ id: UUID, nombre: "Técnico" }, { id: UUID, nombre: "Administrador" }]
```

**Health Check**
```
GET /api/health
Response: { status: "ok", version: "1.0.0" }
```

### PWA Mobile - IndexedDB Schema

```typescript
// Object Stores
interface HojaDeRutaLocal {
  id: string;  // UUID
  fecha: string;  // ISO date
  clienteNombre: string;
  clienteDireccion: string;
  clienteTelefono: string;
  rangoHorario: string;
  tipoEquipo: string;
  marca: string;
  modelo: string;
  enGarantia: boolean;
  defectoManifestado: string;
  tecnicoId: string | null;
  estado: 'pendiente' | 'asignada' | 'descargada' | 'completada';
  syncStatus: 'SYNCED' | 'PENDING_SYNC';
  lastSyncedAt: string | null;  // ISO timestamp
  createdAt: string;
  updatedAt: string;
}

interface AuthTokens {
  id: 'current';  // Single record
  accessToken: string;
  refreshToken: string;
  expiresAt: string;  // ISO timestamp
  userId: string;
  userEmail: string;
  userRole: string;
}

interface AppConfig {
  id: 'config';  // Single record
  endpointMode: 'local' | 'remote';
  localEndpoint: string;  // e.g., "http://192.168.1.100:5000"
  remoteEndpoint: string;  // e.g., "https://api.repapp.com"
  tenantId: string | null;
}

// Indexes
// HojaDeRutaLocal: by tecnicoId, by fecha, by syncStatus
```

### PWA Desktop - IndexedDB Schema

```typescript
interface UsuarioCache {
  id: string;  // UUID
  email: string;
  nombre: string;
  apellido: string;
  rol: 'tecnico' | 'administrador';
  activo: boolean;
  cachedAt: string;  // ISO timestamp
}

interface HojaDeRutaCache {
  id: string;  // UUID
  fecha: string;
  clienteNombre: string;
  tecnicoId: string | null;
  estado: string;
  cachedAt: string;
}

interface AuthTokens {
  // Same as PWA Mobile
}

// Indexes
// UsuarioCache: by rol, by activo
// HojaDeRutaCache: by fecha, by tecnicoId
```

### API Gateway Cloud - WebSocket Protocol

**Handshake (Agente → Gateway)**
```json
{
  "type": "connect",
  "tenantId": "uuid-tenant",
  "tenantSecret": "secret-hash",
  "version": "1.0.0"
}
```

**Gateway Response**
```json
{
  "type": "connected",
  "sessionId": "uuid-session",
  "status": "ok"
}
```

**Keep-Alive (Agente → Gateway, cada 30s)**
```json
{
  "type": "ping",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

**Gateway Response**
```json
{
  "type": "pong",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

**Request Relay (Gateway → Agente)**
```json
{
  "type": "request",
  "requestId": "uuid-request",
  "method": "GET",
  "path": "/api/v1/hojas-ruta",
  "headers": {
    "Authorization": "Bearer ...",
    "X-Client-Version": "1.0.0"
  },
  "body": null
}
```

**Response Relay (Agente → Gateway)**
```json
{
  "type": "response",
  "requestId": "uuid-request",
  "statusCode": 200,
  "headers": {
    "Content-Type": "application/json",
    "X-API-Version": "1.0.0"
  },
  "body": "..."
}
```

### Agente de Conectividad - Configuration

```json
{
  "tenantId": "uuid-tenant",
  "tenantSecret": "secret-hash",
  "gatewayUrl": "wss://gateway.repapp.com/connect",
  "backendUrl": "http://localhost:5000",
  "keepAliveIntervalSeconds": 30,
  "reconnectBackoff": {
    "initialDelaySeconds": 5,
    "maxDelaySeconds": 300,
    "multiplier": 2
  },
  "healthCheckPort": 9000,
  "logging": {
    "level": "info",
    "file": "/var/log/repapp-agent.log"
  }
}
```

## Data Models

### Domain Entities

**Rol** (Security Database)
```csharp
public class Rol
{
    public Guid Id { get; private set; }
    public string Nombre { get; private set; }  // "Técnico", "Administrador"
    public string Descripcion { get; private set; }
    public bool Activo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    
    private Rol() { }
    
    public static Rol Crear(Guid id, string nombre, string descripcion)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("Nombre del rol es requerido");
            
        return new Rol
        {
            Id = id,
            Nombre = nombre,
            Descripcion = descripcion,
            Activo = true,
            CreatedAt = DateTime.UtcNow
        };
    }
    
    public void Desactivar()
    {
        Activo = false;
    }
    
    public bool EsTecnico() => Nombre.Equals("Técnico", StringComparison.OrdinalIgnoreCase);
    public bool EsAdministrador() => Nombre.Equals("Administrador", StringComparison.OrdinalIgnoreCase);
}
```

**Usuario** (Security Database)
```csharp
public class Usuario
{
    public Guid Id { get; private set; }
    public Email Email { get; private set; }  // Value Object
    public string PasswordHash { get; private set; }
    public string Nombre { get; private set; }
    public string Apellido { get; private set; }
    public Guid RolId { get; private set; }
    public Rol Rol { get; private set; }  // Navigation property
    public bool Activo { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    
    private Usuario() { }
    
    public static Usuario Crear(
        Guid id,
        Email email,
        string passwordHash,
        string nombre,
        string apellido,
        Guid rolId)
    {
        if (string.IsNullOrWhiteSpace(nombre))
            throw new DomainException("Nombre es requerido");
        if (string.IsNullOrWhiteSpace(apellido))
            throw new DomainException("Apellido es requerido");
            
        return new Usuario
        {
            Id = id,
            Email = email,
            PasswordHash = passwordHash,
            Nombre = nombre,
            Apellido = apellido,
            RolId = rolId,
            Activo = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
    
    public void Desactivar()
    {
        Activo = false;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void ActualizarDatos(string nombre, string apellido)
    {
        if (!string.IsNullOrWhiteSpace(nombre))
            Nombre = nombre;
        if (!string.IsNullOrWhiteSpace(apellido))
            Apellido = apellido;
        UpdatedAt = DateTime.UtcNow;
    }
}
```

**HojaDeRuta** (Negocio Database)
```csharp
public class HojaDeRuta
{
    public Guid Id { get; private set; }
    public DateTime Fecha { get; private set; }
    public string ClienteNombre { get; private set; }
    public string ClienteDireccion { get; private set; }
    public string ClienteTelefono { get; private set; }
    public string RangoHorario { get; private set; }
    public string TipoEquipo { get; private set; }
    public string Marca { get; private set; }
    public string Modelo { get; private set; }
    public bool EnGarantia { get; private set; }
    public string DefectoManifestado { get; private set; }
    public Guid? TecnicoId { get; private set; }  // Cross-database reference (no FK)
    public EstadoHojaDeRuta Estado { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    
    private HojaDeRuta() { }
    
    public static HojaDeRuta Crear(
        Guid id,
        DateTime fecha,
        string clienteNombre,
        string clienteDireccion,
        string clienteTelefono,
        string rangoHorario,
        string tipoEquipo,
        string marca,
        string modelo,
        bool enGarantia,
        string defectoManifestado)
    {
        // Validaciones de dominio
        if (fecha.Date < DateTime.UtcNow.Date)
            throw new DomainException("La fecha debe ser igual o posterior a hoy");
        if (string.IsNullOrWhiteSpace(clienteNombre))
            throw new DomainException("Nombre del cliente es requerido");
        if (string.IsNullOrWhiteSpace(clienteDireccion))
            throw new DomainException("Dirección del cliente es requerida");
            
        return new HojaDeRuta
        {
            Id = id,
            Fecha = fecha.Date,
            ClienteNombre = clienteNombre,
            ClienteDireccion = clienteDireccion,
            ClienteTelefono = clienteTelefono,
            RangoHorario = rangoHorario,
            TipoEquipo = tipoEquipo,
            Marca = marca,
            Modelo = modelo,
            EnGarantia = enGarantia,
            DefectoManifestado = defectoManifestado,
            TecnicoId = null,
            Estado = EstadoHojaDeRuta.Pendiente,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
    }
    
    public void AsignarTecnico(Guid tecnicoId)
    {
        TecnicoId = tecnicoId;
        Estado = EstadoHojaDeRuta.Asignada;
        UpdatedAt = DateTime.UtcNow;
    }
    
    public void MarcarDescargada()
    {
        if (Estado != EstadoHojaDeRuta.Asignada)
            throw new DomainException("Solo hojas asignadas pueden marcarse como descargadas");
        Estado = EstadoHojaDeRuta.Descargada;
        UpdatedAt = DateTime.UtcNow;
    }
}

public enum EstadoHojaDeRuta
{
    Pendiente,
    Asignada,
    Descargada,
    Completada
}
```

**Value Objects**
```csharp
public class Email : ValueObject
{
    public string Value { get; private set; }
    
    private Email() { }
    
    public static Email Crear(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email es requerido");
            
        // Validación básica de formato
        if (!email.Contains("@") || !email.Contains("."))
            throw new DomainException("Formato de email inválido");
            
        return new Email { Value = email.ToLowerInvariant() };
    }
    
    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Value;
    }
}
```

### PostgreSQL Schema

El sistema utiliza tres bases de datos PostgreSQL separadas para organizar responsabilidades:

**Database: repapp_master_{nombreempresa}**
```sql
-- Tabla: instalaciones
CREATE TABLE instalaciones (
    id UUID PRIMARY KEY,
    nombre_empresa VARCHAR(255) NOT NULL,
    slug VARCHAR(100) NOT NULL UNIQUE,
    fecha_instalacion TIMESTAMP NOT NULL DEFAULT NOW(),
    activa BOOLEAN NOT NULL DEFAULT TRUE
);

-- Tabla: backup_logs
CREATE TABLE backup_logs (
    id UUID PRIMARY KEY,
    instalacion_id UUID NOT NULL,
    tipo VARCHAR(20) NOT NULL CHECK (tipo IN ('manual', 'automatico')),
    fecha TIMESTAMP NOT NULL DEFAULT NOW(),
    estado VARCHAR(20) NOT NULL CHECK (estado IN ('exitoso', 'fallido')),
    ruta_archivo VARCHAR(500),
    mensaje_error TEXT,
    FOREIGN KEY (instalacion_id) REFERENCES instalaciones(id)
);

CREATE INDEX idx_backup_logs_instalacion ON backup_logs(instalacion_id);
CREATE INDEX idx_backup_logs_fecha ON backup_logs(fecha);

-- Tabla: schema_migrations
CREATE TABLE schema_migrations (
    version VARCHAR(50) PRIMARY KEY,
    applied_at TIMESTAMP NOT NULL DEFAULT NOW(),
    description TEXT,
    database_name VARCHAR(50) NOT NULL  -- 'master', 'security', 'negocio'
);
```

**Database: repapp_security_{nombreempresa}**
```sql
-- Tabla: roles
CREATE TABLE roles (
    id UUID PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL UNIQUE,
    descripcion VARCHAR(255),
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_roles_nombre ON roles(nombre);
CREATE INDEX idx_roles_activo ON roles(activo);

-- Insertar roles predefinidos
INSERT INTO roles (id, nombre, descripcion) VALUES
    (gen_random_uuid(), 'Técnico', 'Usuario técnico de campo con acceso a hojas de ruta asignadas'),
    (gen_random_uuid(), 'Administrador', 'Usuario administrativo con acceso completo al sistema');

-- Tabla: usuarios
CREATE TABLE usuarios (
    id UUID PRIMARY KEY,
    email VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    apellido VARCHAR(100) NOT NULL,
    rol_id UUID NOT NULL,
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (rol_id) REFERENCES roles(id)
);

CREATE INDEX idx_usuarios_email ON usuarios(email);
CREATE INDEX idx_usuarios_rol ON usuarios(rol_id);
CREATE INDEX idx_usuarios_activo ON usuarios(activo);

-- Tabla: refresh_tokens
CREATE TABLE refresh_tokens (
    id UUID PRIMARY KEY,
    usuario_id UUID NOT NULL,
    token_hash VARCHAR(255) NOT NULL UNIQUE,
    expires_at TIMESTAMP NOT NULL,
    revoked BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (usuario_id) REFERENCES usuarios(id)
);

CREATE INDEX idx_refresh_tokens_usuario ON refresh_tokens(usuario_id);
CREATE INDEX idx_refresh_tokens_hash ON refresh_tokens(token_hash);
CREATE INDEX idx_refresh_tokens_expires ON refresh_tokens(expires_at);
```

**Database: repapp_negocio_{nombreempresa}**
```sql
-- Tabla: hojas_de_ruta
CREATE TABLE hojas_de_ruta (
    id UUID PRIMARY KEY,
    fecha DATE NOT NULL,
    cliente_nombre VARCHAR(255) NOT NULL,
    cliente_direccion VARCHAR(500) NOT NULL,
    cliente_telefono VARCHAR(50),
    rango_horario VARCHAR(100),
    tipo_equipo VARCHAR(100) NOT NULL,
    marca VARCHAR(100),
    modelo VARCHAR(100),
    en_garantia BOOLEAN NOT NULL DEFAULT FALSE,
    defecto_manifestado TEXT,
    tecnico_id UUID,  -- Cross-database reference (no FK constraint)
    estado VARCHAR(20) NOT NULL CHECK (estado IN ('pendiente', 'asignada', 'descargada', 'completada')),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

CREATE INDEX idx_hojas_ruta_tecnico ON hojas_de_ruta(tecnico_id);
CREATE INDEX idx_hojas_ruta_fecha ON hojas_de_ruta(fecha);
CREATE INDEX idx_hojas_ruta_estado ON hojas_de_ruta(estado);

-- Nota: tecnico_id no tiene FK constraint porque referencia a usuarios en otra base de datos
-- La validación de integridad referencial se realiza en la capa de aplicación
```

### Database Configuration

El sistema utiliza tres bases de datos PostgreSQL separadas con responsabilidades específicas:

**1. Master Database** (`repapp_master_{nombreempresa}`)
- Gestión de instalaciones
- Logs de backup y restore
- Control de migraciones de todas las bases
- Operaciones de sistema

**2. Security Database** (`repapp_security_{nombreempresa}`)
- Usuarios y autenticación
- Roles y permisos
- Tokens de refresh
- Auditoría de accesos

**3. Negocio Database** (`repapp_negocio_{nombreempresa}`)
- Hojas de ruta
- Clientes (futuro)
- Equipos (futuro)
- Órdenes de reparación (futuro)

**Configuración mediante variables de entorno:**

```bash
# Master Database
REPAPP_MASTER_DB_HOST=localhost
REPAPP_MASTER_DB_PORT=5432
REPAPP_MASTER_DB_NAME=repapp_master_{nombreempresa}
REPAPP_MASTER_DB_USER=repapp_user
REPAPP_MASTER_DB_PASSWORD=secure_password

# Security Database
REPAPP_SECURITY_DB_HOST=localhost
REPAPP_SECURITY_DB_PORT=5432
REPAPP_SECURITY_DB_NAME=repapp_security_{nombreempresa}
REPAPP_SECURITY_DB_USER=repapp_user
REPAPP_SECURITY_DB_PASSWORD=secure_password

# Negocio Database
REPAPP_NEGOCIO_DB_HOST=localhost
REPAPP_NEGOCIO_DB_PORT=5432
REPAPP_NEGOCIO_DB_NAME=repapp_negocio_{nombreempresa}
REPAPP_NEGOCIO_DB_USER=repapp_user
REPAPP_NEGOCIO_DB_PASSWORD=secure_password
```

**Connection Strings generadas:**
```
Master: Host={REPAPP_MASTER_DB_HOST};Port={REPAPP_MASTER_DB_PORT};Database={REPAPP_MASTER_DB_NAME};Username={REPAPP_MASTER_DB_USER};Password={REPAPP_MASTER_DB_PASSWORD}

Security: Host={REPAPP_SECURITY_DB_HOST};Port={REPAPP_SECURITY_DB_PORT};Database={REPAPP_SECURITY_DB_NAME};Username={REPAPP_SECURITY_DB_USER};Password={REPAPP_SECURITY_DB_PASSWORD}

Negocio: Host={REPAPP_NEGOCIO_DB_HOST};Port={REPAPP_NEGOCIO_DB_PORT};Database={REPAPP_NEGOCIO_DB_NAME};Username={REPAPP_NEGOCIO_DB_USER};Password={REPAPP_NEGOCIO_DB_PASSWORD}
```

**Convención de nombres:**
- Formato: `{product}_{context}_{nombreempresa}`
- Ejemplos: 
  - `repapp_master_acmereparaciones`
  - `repapp_security_acmereparaciones`
  - `repapp_negocio_acmereparaciones`
- El slug se genera automáticamente durante instalación
- Caracteres permitidos: a-z, 0-9, guión bajo

**Entity Framework Core - Múltiples DbContexts:**

```csharp
// MasterDbContext.cs
public class MasterDbContext : DbContext
{
    public DbSet<Instalacion> Instalaciones { get; set; }
    public DbSet<BackupLog> BackupLogs { get; set; }
    public DbSet<SchemaMigration> SchemaMigrations { get; set; }
}

// SecurityDbContext.cs
public class SecurityDbContext : DbContext
{
    public DbSet<Usuario> Usuarios { get; set; }
    public DbSet<Rol> Roles { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }
}

// NegocioDbContext.cs
public class NegocioDbContext : DbContext
{
    public DbSet<HojaDeRuta> HojasDeRuta { get; set; }
}
```

**Nota sobre relaciones cross-database:**
- `HojaDeRuta.tecnico_id` referencia a `Usuario.id` pero están en bases diferentes
- No se puede usar Foreign Key constraint de PostgreSQL
- La validación de integridad referencial se realiza en la capa de aplicación
- El sistema valida que el técnico existe antes de asignar una hoja de ruta

## Correctness Properties


A property is a characteristic or behavior that should hold true across all valid executions of a system—essentially, a formal statement about what the system should do. Properties serve as the bridge between human-readable specifications and machine-verifiable correctness guarantees.

### Property Reflection

After analyzing all acceptance criteria, several patterns emerged that allow us to consolidate redundant properties:

**Offline Operation**: Multiple requirements (1.1, 5.2, 5.3, 13.1, 13.2) describe offline behavior. These can be consolidated into comprehensive properties about offline resilience.

**Token Management**: Requirements 2.1-2.8 and 14.1 describe various aspects of JWT token lifecycle. These can be consolidated into properties about token generation, refresh, and expiration.

**Data Synchronization**: Requirements 1.2, 1.3, 8.1-8.8 describe sync behavior. These can be consolidated into properties about sync triggering, ordering, and conflict resolution.

**UUID Usage**: Requirements 1.4, 9.1-9.5 all relate to UUID generation and validation. These can be consolidated into properties about ID generation and uniqueness.

**Data Persistence**: Requirements 4.1, 4.2, 12.2, 12.3 describe storage in IndexedDB. These can be consolidated into properties about data persistence.

**Validation**: Requirements 6.1, 6.4, 13.3, 22.3 describe validation behavior. These can be consolidated into properties about input validation.

### Core Properties

**Property 1: Offline Resilience**
*For any* PWA operation (view data, navigate UI, read cached data), when the Backend is unavailable or offline, the operation should complete successfully without showing connection errors.
**Validates: Requirements 1.1, 5.2, 13.1, 13.2**

**Property 2: Offline Data Persistence with Sync Status**
*For any* data modification performed offline in a PWA, the data should be stored in IndexedDB with syncStatus set to PENDING_SYNC and include a timestamp.
**Validates: Requirements 1.2, 4.1, 12.2**

**Property 3: Automatic Sync Trigger on Connection**
*For any* PWA with PENDING_SYNC records, when network connection is detected as available, the sync process should be initiated automatically within a reasonable time window.
**Validates: Requirements 1.3, 8.1**

**Property 4: UUID Generation for All Entities**
*For any* entity created in the system (Backend or PWA), the entity ID should be a valid UUID v4 format.
**Validates: Requirements 1.4, 9.2, 9.4**

**Property 5: Backend as Source of Truth**
*For any* data conflict during synchronization where the same UUID exists with different data, the Backend version should be preserved and the client version should be updated to match.
**Validates: Requirements 1.5, 8.6**

**Property 6: Dual Token Generation**
*For any* successful authentication with valid credentials, the system should return both an Access Token (with 15-minute expiration) and a Refresh Token (with 90-day expiration).
**Validates: Requirements 2.1, 14.1**

**Property 7: Token Storage in IndexedDB**
*For any* successful authentication, both Access Token and Refresh Token should be stored in the PWA's IndexedDB within the AuthTokens object store.
**Validates: Requirements 2.2**

**Property 8: Automatic Token Refresh**
*For any* API request where the Access Token has expired but the Refresh Token is still valid, the PWA should automatically use the Refresh Token to obtain a new Access Token before retrying the request.
**Validates: Requirements 2.3, 2.5**

**Property 9: Offline Operation with Expired Access Token**
*For any* PWA operation when offline and the Access Token has expired, the operation should proceed using cached data without requiring token revalidation.
**Validates: Requirements 2.4**

**Property 10: Token Revocation on User Deactivation**
*For any* user that is deactivated by an administrator, all subsequent API requests using that user's tokens should be rejected with an authentication error.
**Validates: Requirements 2.7**

**Property 11: Session Persistence Across Restarts**
*For any* PWA session with valid tokens stored in IndexedDB, restarting the application should restore the session without requiring re-authentication.
**Validates: Requirements 2.8**

**Property 12: JWT Role-Based Payload**
*For any* JWT token generated by the Backend, the payload should contain userId, roleId, roleName, email, exp (expiration), and iat (issued at) fields.
**Validates: Requirements 2.10, 14.7**

**Property 13: Técnico-Specific Hoja Filtering**
*For any* técnico user viewing Hojas de Ruta, only hojas where tecnicoId matches the user's ID should be displayed.
**Validates: Requirements 3.1**

**Property 14: Online Data Source Selection**
*For any* PWA operation when online, data should be fetched from the Backend API rather than from IndexedDB cache.
**Validates: Requirements 3.2**

**Property 15: Offline Data Source Selection**
*For any* PWA operation when offline, data should be retrieved from IndexedDB rather than attempting Backend API calls.
**Validates: Requirements 3.3**

**Property 16: Hoja de Ruta Display Completeness**
*For any* Hoja de Ruta rendered in the UI, the display should include fecha, clienteNombre, clienteDireccion, and tipoEquipo fields.
**Validates: Requirements 3.4**

**Property 17: Download Marks Offline Availability**
*For any* Hoja de Ruta successfully downloaded to IndexedDB, the hoja should be marked with a flag indicating offline availability.
**Validates: Requirements 4.2, 4.5**

**Property 18: Related Data Download**
*For any* Hoja de Ruta downloaded for offline use, all related data (cliente information, historial) should also be stored in IndexedDB.
**Validates: Requirements 4.4**

**Property 19: Desktop Cached Data Access**
*For any* critical data type (usuarios, hojas de ruta recientes) in PWA Desktop, the data should be cached in IndexedDB for offline access.
**Validates: Requirements 5.4, 12.3**

**Property 20: Backend Reconnection Detection**
*For any* PWA Desktop instance, when the Backend transitions from unavailable to available, the PWA should detect this change and resume normal operation within a reasonable time window.
**Validates: Requirements 5.6**

**Property 21: Required Field Validation**
*For any* Hoja de Ruta creation form submission, all required fields (fecha, clienteNombre, clienteDireccion, tipoEquipo) should be validated before sending to the Backend.
**Validates: Requirements 6.1**

**Property 22: UUID Assignment on Creation**
*For any* Hoja de Ruta created in PWA Desktop, a valid UUID should be generated and included in the request to the Backend.
**Validates: Requirements 6.2**

**Property 23: Successful Creation Persistence**
*For any* Hoja de Ruta successfully created via the API, the hoja should be retrievable from PostgreSQL with all submitted fields intact.
**Validates: Requirements 6.3**

**Property 24: Field-Specific Validation Errors**
*For any* form submission with validation errors, each error message should specify which field failed validation and why.
**Validates: Requirements 6.4, 13.3**

**Property 25: Técnico Assignment Update**
*For any* Hoja de Ruta assignment operation, the hoja's tecnicoId field should be updated to the assigned técnico's ID and the estado should change to "asignada".
**Validates: Requirements 7.2, 7.3**

**Property 26: Técnico Workload Display**
*For any* técnico with assigned Hojas de Ruta, the PWA Desktop should display the count of their current assignments.
**Validates: Requirements 7.4**

**Property 27: Hoja Reassignment**
*For any* Hoja de Ruta already assigned to a técnico, reassigning it to a different técnico should update the tecnicoId to the new técnico's ID.
**Validates: Requirements 7.5**

**Property 28: Sync Phase Ordering**
*For any* synchronization process, the pull phase (Backend → Client) should complete before the push phase (Client → Backend) begins.
**Validates: Requirements 8.2**

**Property 29: PENDING_SYNC Timestamp Ordering**
*For any* set of records with syncStatus PENDING_SYNC, they should be sent to the Backend in ascending order of their creation timestamp.
**Validates: Requirements 8.3**

**Property 30: UUID Existence Check Before Insert**
*For any* Backend insert operation with a UUID, the system should first check if that UUID already exists in the database.
**Validates: Requirements 8.4**

**Property 31: Idempotent Sync Operations**
*For any* sync operation where the Backend receives a record with an existing UUID and identical data, the operation should succeed without error or data modification.
**Validates: Requirements 8.5**

**Property 32: Sync Success Status Update**
*For any* record successfully synchronized with the Backend, the PWA should update its syncStatus to SYNCED and store the sync timestamp.
**Validates: Requirements 8.7**

**Property 33: Sync Failure Retry with Backoff**
*For any* sync operation that fails, the PWA should retry with exponential backoff delays (1s, 2s, 4s, 8s, max 60s).
**Validates: Requirements 8.8**

**Property 34: Sync Status Visual Indicator**
*For any* sync state (sincronizado, pendiente, sincronizando, error), the PWA should display a corresponding visual indicator.
**Validates: Requirements 8.10**

**Property 35: Backend UUID Primary Keys**
*For any* entity table in PostgreSQL, the primary key column should be of type UUID.
**Validates: Requirements 9.1**

**Property 36: Client-Generated UUID Acceptance**
*For any* Backend insert operation, the system should accept and use UUID values provided by the client rather than generating new ones.
**Validates: Requirements 9.3**

**Property 37: UUID Format Validation**
*For any* API request containing a UUID parameter, the Backend should validate the UUID format and reject invalid formats with a specific error.
**Validates: Requirements 9.4**

**Property 38: Duplicate UUID Rejection**
*For any* insert operation with a UUID that already exists in the database, the Backend should reject the operation and return a specific duplicate error.
**Validates: Requirements 9.5**

**Property 39: Email Uniqueness Validation**
*For any* user creation operation, the system should validate that the email is unique and reject duplicate emails with a specific error.
**Validates: Requirements 10.1**

**Property 40: Password Hashing**
*For any* user created in the Backend, the password should be hashed using bcrypt with a work factor of at least 12, and the plain text password should never be stored.
**Validates: Requirements 10.2, 14.2**

**Property 41: Partial User Updates**
*For any* user update operation, only the fields included in the request should be modified, leaving other fields unchanged.
**Validates: Requirements 10.3**

**Property 42: Soft Delete for Users**
*For any* user deactivation operation, the user record should remain in the database with the activo field set to false rather than being deleted.
**Validates: Requirements 10.4, 22.4**

**Property 43: User Role Filtering**
*For any* user list request with a role name filter (e.g., "Técnico"), only users with that role should be returned.
**Validates: Requirements 10.5**

**Property 44: Predefined Roles Creation**
*For any* fresh installation of the system, the Security database should contain exactly two predefined roles: "Técnico" and "Administrador".
**Validates: Requirements 22.6**

**Property 45: Old Data Cleanup**
*For any* Hoja de Ruta with fecha more than 90 days in the past and syncStatus SYNCED, the PWA should remove it from IndexedDB during cleanup operations.
**Validates: Requirements 12.5**

**Property 46: PENDING_SYNC Data Preservation**
*For any* record with syncStatus PENDING_SYNC, it should never be automatically deleted regardless of age.
**Validates: Requirements 12.6**

**Property 47: Offline Mode Activation on Backend Failure**
*For any* PWA that detects Backend unavailability, the PWA should automatically activate offline mode and continue operating with cached data.
**Validates: Requirements 13.2**

**Property 48: Error Logging with Context**
*For any* unexpected error in the system, the error should be logged with sufficient context (timestamp, user ID, operation, stack trace) for debugging.
**Validates: Requirements 13.4**

**Property 49: Transient Failure Retry**
*For any* Backend operation that fails with a transient error (network timeout, temporary unavailability), the system should automatically retry the operation.
**Validates: Requirements 13.5**

**Property 50: Role-Based Authorization**
*For any* API endpoint with role restrictions, requests from users without the required role should be rejected with a 403 Forbidden error.
**Validates: Requirements 14.3**

**Property 51: Auth Endpoint Rate Limiting**
*For any* authentication endpoint, requests from the same IP address should be limited to a maximum of 5 attempts per minute.
**Validates: Requirements 14.4**

**Property 52: Refresh Token Revocation List**
*For any* Refresh Token that is revoked (user logout, user deactivation), the token should be added to the revoked tokens table in the database.
**Validates: Requirements 14.5**

**Property 53: No Plain Text Password Storage**
*For any* storage location in the PWAs (IndexedDB, localStorage, memory), plain text passwords should never be stored, only JWT tokens.
**Validates: Requirements 14.6**

**Property 54: Gateway Request Routing**
*For any* request received by the API Gateway with a valid tenant_id, the request should be routed to the corresponding Backend via the established WebSocket connection.
**Validates: Requirements 19.4**

**Property 55: Gateway Stateless Relay**
*For any* request processed by the API Gateway, no business data should be persisted in the Gateway; it should only relay requests and responses.
**Validates: Requirements 19.5**

**Property 56: Agent Reconnection with Backoff**
*For any* WebSocket disconnection between Agente and Gateway, the Agente should attempt reconnection with exponential backoff (5s, 10s, 20s, 40s, max 5min).
**Validates: Requirements 19.6**

**Property 57: Multi-Tenant Routing**
*For any* API Gateway with multiple connected Backends, requests should be routed to the correct Backend based on the tenant_id in the request.
**Validates: Requirements 19.7**

**Property 58: Bidirectional WebSocket Communication**
*For any* established WebSocket connection between Agente and Gateway, messages should be successfully transmitted in both directions (Gateway → Agente and Agente → Gateway).
**Validates: Requirements 20.2**

**Property 59: Agent Authentication**
*For any* Agente attempting to connect to the Gateway, the connection should only be established after successful authentication using tenant_id and tenant_secret.
**Validates: Requirements 20.4**

**Property 60: Data Model Field Completeness**
*For any* Usuario, Rol, or HojaDeRuta entity, all required fields as specified in the data model should be present and non-null (except explicitly nullable fields).
**Validates: Requirements 22.1**

**Property 61: Foreign Key Relationship Enforcement**
*For any* Usuario with a rol_id, the rol_id should reference an existing Rol in the Security database.
**Validates: Requirements 22.2**

**Property 62: Cross-Database Reference Validation**
*For any* HojaDeRuta with a non-null tecnico_id, the application layer should validate that the tecnico_id references an existing Usuario before persisting.
**Validates: Requirements 22.2**

**Property 63: Domain Constraint Validation**
*For any* entity creation or update, all domain constraints (email format, fecha >= today, UUID format, unique email, unique role name) should be validated and violations should be rejected.
**Validates: Requirements 22.3**

**Property 64: Soft Delete for Roles**
*For any* Rol deactivation operation, the rol record should remain in the database with the activo field set to false rather than being deleted.
**Validates: Requirements 22.4**

**Property 65: Connection Mode Support**
*For any* PWA Mobile configuration, both "local" mode (direct IP connection) and "remote" mode (via Gateway) should be supported and functional.
**Validates: Requirements 23.3**

**Property 66: Endpoint Configuration Persistence**
*For any* endpoint configuration change in PWA Mobile, the new configuration should be stored in IndexedDB and persist across app restarts.
**Validates: Requirements 23.4**

**Property 67: Mode Switching Data Preservation**
*For any* PWA Mobile switching between local and remote connection modes, all offline data in IndexedDB should remain intact and accessible.
**Validates: Requirements 23.7**

**Property 68: API Version in URL**
*For any* Backend API endpoint, the URL should include the version prefix (e.g., /api/v1/).
**Validates: Requirements 24.1**

**Property 69: API Version Response Header**
*For any* Backend API response, the response should include an X-API-Version header indicating the current API version.
**Validates: Requirements 24.2**

**Property 70: Client Version Request Header**
*For any* PWA API request to the Backend, the request should include an X-Client-Version header indicating the PWA version.
**Validates: Requirements 24.3**

**Property 71: Obsolete Version Rejection**
*For any* API request from a client with a version outside the supported range, the Backend should return a 426 Upgrade Required error.
**Validates: Requirements 24.6**

## Error Handling

### Error Categories

**Network Errors**
- Connection timeout: Activate offline mode, show cached data
- DNS resolution failure: Activate offline mode
- Server unreachable: Activate offline mode
- HTTP 5xx errors: Retry with exponential backoff, then activate offline mode

**Validation Errors**
- Client-side validation: Show field-specific errors before submission
- Server-side validation: Display error messages returned from Backend
- UUID format errors: Show specific error about invalid ID format
- Duplicate email: Show specific error about email already in use

**Authentication Errors**
- Invalid credentials (401): Show error message, clear form
- Expired Access Token: Automatically refresh using Refresh Token
- Expired Refresh Token: Redirect to login, show session expired message
- Revoked token: Redirect to login, show account deactivated message
- Rate limit exceeded (429): Show error, disable login button temporarily

**Synchronization Errors**
- Conflict (same UUID, different data): Backend wins, update local data
- Network error during sync: Maintain PENDING_SYNC status, retry with backoff
- Server error during sync: Maintain PENDING_SYNC status, retry with backoff
- Invalid data format: Log error, mark record as failed, notify user

**Gateway/Agent Errors**
- WebSocket connection failure: Retry with exponential backoff
- Authentication failure: Log error, notify administrator
- Backend unreachable from Agent: Return 503 to Gateway
- Timeout waiting for Backend response: Return 504 to Gateway

### Error Response Format

All Backend API errors follow this format:

```json
{
  "error": {
    "code": "VALIDATION_ERROR",
    "message": "Los datos proporcionados no son válidos",
    "details": [
      {
        "field": "email",
        "message": "El formato del email es inválido"
      },
      {
        "field": "fecha",
        "message": "La fecha debe ser igual o posterior a hoy"
      }
    ],
    "timestamp": "2024-01-15T10:30:00Z",
    "requestId": "uuid-request"
  }
}
```

### Retry Strategies

**Exponential Backoff for Sync**
- Initial delay: 1 second
- Multiplier: 2x
- Maximum delay: 60 seconds
- Maximum attempts: Unlimited (continues until success)

**Exponential Backoff for Agent Reconnection**
- Initial delay: 5 seconds
- Multiplier: 2x
- Maximum delay: 5 minutes
- Maximum attempts: Unlimited (continues until success)

**Transient Backend Errors**
- Initial delay: 100ms
- Multiplier: 2x
- Maximum delay: 5 seconds
- Maximum attempts: 3

## Testing Strategy

### Dual Testing Approach

The system requires both unit testing and property-based testing for comprehensive coverage:

**Unit Tests**: Verify specific examples, edge cases, and error conditions
- Specific authentication scenarios (valid/invalid credentials)
- Edge cases (empty lists, null values, boundary dates)
- Error conditions (network failures, validation errors)
- Integration points between components

**Property-Based Tests**: Verify universal properties across all inputs
- Run minimum 100 iterations per property test
- Generate random valid inputs to test properties
- Each property test references its design document property
- Tag format: **Feature: repapp-architecture, Property {number}: {property_text}**

### Property-Based Testing Configuration

**Technology Selection**:
- Backend (.NET 8): Use FsCheck or CsCheck for property-based testing
- PWA (TypeScript): Use fast-check for property-based testing
- Minimum 100 iterations per property test to ensure comprehensive coverage

**Test Organization**:
- Each correctness property should have exactly ONE property-based test
- Property tests should be placed close to implementation to catch errors early
- Each test must include a comment tag referencing the design property

**Example Property Test (TypeScript with fast-check)**:

```typescript
// Feature: repapp-architecture, Property 4: UUID Generation for All Entities
test('all created entities have valid UUID v4 format', () => {
  fc.assert(
    fc.property(
      fc.record({
        fecha: fc.date(),
        clienteNombre: fc.string({ minLength: 1 }),
        clienteDireccion: fc.string({ minLength: 1 }),
        // ... other fields
      }),
      (hojaData) => {
        const hoja = crearHojaDeRuta(hojaData);
        const uuidRegex = /^[0-9a-f]{8}-[0-9a-f]{4}-4[0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
        expect(hoja.id).toMatch(uuidRegex);
      }
    ),
    { numRuns: 100 }
  );
});
```

**Example Property Test (C# with FsCheck)**:

```csharp
// Feature: repapp-architecture, Property 40: Password Hashing
[Property]
public Property AllPasswordsAreHashedWithBcrypt()
{
    return Prop.ForAll<string, string, string, string>(
        (email, password, nombre, apellido) =>
        {
            var usuario = Usuario.Crear(
                Guid.NewGuid(),
                Email.Crear(email),
                passwordHashingService.Hash(password),
                nombre,
                apellido,
                Rol.Tecnico
            );
            
            return usuario.PasswordHash.StartsWith("$2a$") || 
                   usuario.PasswordHash.StartsWith("$2b$") ||
                   usuario.PasswordHash.StartsWith("$2y$");
        }
    ).When(email => IsValidEmail(email) && 
           !string.IsNullOrWhiteSpace(password) &&
           !string.IsNullOrWhiteSpace(nombre) &&
           !string.IsNullOrWhiteSpace(apellido))
     .QuickCheckThrowOnFailure(100);
}
```

### Unit Testing Focus Areas

**Authentication Flow**
- Valid credentials return both tokens
- Invalid credentials return 401
- Expired Refresh Token requires re-authentication
- Token refresh works with valid Refresh Token

**Offline Operation**
- PWA continues working when Backend is down
- Data is stored with PENDING_SYNC status
- Cached data is displayed when offline

**Synchronization**
- Pull phase completes before push phase
- PENDING_SYNC records are sent in timestamp order
- Conflicts are resolved with Backend as source of truth

**Validation**
- Required fields are validated
- Email format is validated
- Date constraints are enforced (fecha >= today)
- UUID format is validated

**Error Handling**
- Network errors activate offline mode
- Validation errors show field-specific messages
- Sync errors trigger retry with backoff

### Integration Testing

**End-to-End Scenarios**:
- Complete authentication flow (login → token storage → API call → token refresh)
- Complete Hoja de Ruta lifecycle (create → assign → download → view offline)
- Complete sync cycle (offline changes → connection restored → sync → verify)
- Gateway routing (PWA Mobile → Gateway → Agent → Backend → response)

**Component Integration**:
- PWA Desktop ↔ Backend (localhost communication)
- PWA Mobile ↔ IndexedDB (offline storage)
- Backend ↔ PostgreSQL (data persistence)
- Agent ↔ Gateway (WebSocket communication)
- Gateway ↔ PWA Mobile (HTTPS communication)

### Test Data Management

**Test Database**:
- Use separate test database with same schema
- Reset database between test runs
- Seed with minimal test data (test users, test hojas)

**Test IndexedDB**:
- Use separate IndexedDB database for tests
- Clear between test runs
- Mock IndexedDB for unit tests

**Test Gateway/Agent**:
- Use test Gateway endpoint for integration tests
- Mock WebSocket connections for unit tests
- Test reconnection scenarios with controlled disconnections
