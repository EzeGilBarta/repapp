# Implementation Plan: RepApp Architecture

## Overview

This implementation plan breaks down the RepApp architecture into discrete, incremental coding tasks. The system consists of four main components:

1. **Backend**: ASP.NET Core .NET 8 with Clean Architecture and PostgreSQL (3 databases)
2. **PWA Mobile**: React + TypeScript with IndexedDB for offline-first operation
3. **PWA Desktop**: React + TypeScript with IndexedDB for offline-capable operation
4. **Cloud Infrastructure**: API Gateway (Cloudflare Workers) + Connectivity Agent

The MVP focuses on Hoja de Ruta management with persistent authentication and complete remote connectivity infrastructure. Implementation follows Clean Architecture principles with property-based testing for all 71 correctness properties.

## Tasks

### Phase 1: Backend Foundation

- [x] 1. Set up Backend project structure with Clean Architecture
  - Create ASP.NET Core .NET 8 Web API project
  - Set up folder structure: Domain, Application, Infrastructure, API layers
  - Configure dependency injection container
  - Set up appsettings.json with environment variable support for database connections
  - _Requirements: 15.1, 15.2, 17.2, 17.8_

- [x] 2. Configure three PostgreSQL databases with Entity Framework Core
  - [x] 2.1 Create MasterDbContext for Master database
    - Define Instalacion and BackupLog entities
    - Configure connection string from environment variables (REPAPP_MASTER_DB_*)
    - _Requirements: 17.1, 17.2, 22.1_
  
  - [x] 2.2 Create SecurityDbContext for Security database
    - Define Usuario, Rol, and RefreshToken entities
    - Configure connection string from environment variables (REPAPP_SECURITY_DB_*)
    - _Requirements: 17.1, 17.2, 22.1_
  
  - [x] 2.3 Create NegocioDbContext for Negocio database
    - Define HojaDeRuta entity
    - Configure connection string from environment variables (REPAPP_NEGOCIO_DB_*)
    - _Requirements: 17.1, 17.2, 22.1_
  
  - [x] 2.4 Register all three DbContexts in dependency injection
    - Configure each context with its respective connection string
    - Set up connection pooling and timeout settings
    - _Requirements: 17.10_

- [x] 3. Implement Domain Layer entities with UUID support
  - [x] 3.1 Create Rol entity with business logic
    - Implement Crear factory method with validation
    - Implement Desactivar method for soft delete
    - Implement EsTecnico and EsAdministrador helper methods
    - _Requirements: 22.1, 22.3, 22.4_
  
  - [x] 3.2 Create Email value object
    - Implement format validation
    - Implement equality comparison
    - _Requirements: 22.3_
  
  - [x] 3.3 Create Usuario entity with business logic
    - Implement Crear factory method with validation
    - Implement Desactivar and ActualizarDatos methods
    - Include RolId foreign key to Rol
    - _Requirements: 22.1, 22.2, 22.3, 22.4_
  
  - [x] 3.4 Create HojaDeRuta entity with business logic
    - Implement Crear factory method with fecha validation (>= today)
    - Implement AsignarTecnico and MarcarDescargada methods
    - Include TecnicoId as nullable Guid (cross-database reference)
    - Implement EstadoHojaDeRuta enum
    - _Requirements: 22.1, 22.2, 22.3_
  
  - [ ]* 3.5 Write property tests for domain entities

    - **Property 4: UUID Generation for All Entities**
    - **Property 60: Data Model Field Completeness**
    - **Property 63: Domain Constraint Validation**
    - **Validates: Requirements 1.4, 9.2, 22.1, 22.3**

- [x] 4. Create database migration scripts
  - [x] 4.1 Create initial migration for Master database
    - Create instalaciones table with UUID primary key
    - Create backup_logs table
    - Create schema_migrations table
    - Add indexes on instalacion_id, fecha
    - _Requirements: 16.1, 22.1, 22.5_
  
  - [x] 4.2 Create initial migration for Security database
    - Create roles table with UUID primary key
    - Create usuarios table with UUID primary key and rol_id FK
    - Create refresh_tokens table with UUID primary key and usuario_id FK
    - Add indexes on email, rol_id, token_hash, usuario_id
    - Insert predefined roles: "Técnico" and "Administrador"
    - _Requirements: 16.1, 22.1, 22.2, 22.5, 22.6_
  
  - [x] 4.3 Create initial migration for Negocio database
    - Create hojas_de_ruta table with UUID primary key
    - Add tecnico_id column (UUID, nullable, no FK constraint)
    - Add indexes on tecnico_id, fecha, estado
    - _Requirements: 16.1, 22.1, 22.5_
  
  - [x] 4.4 Implement migration execution logic
    - Create migration runner that checks schema_migrations table
    - Implement automatic migration execution on startup
    - Implement idempotent migration scripts
    - _Requirements: 16.2, 16.3, 16.4_

- [x] 5. Implement Infrastructure Layer repositories
  - [x] 5.1 Create RolRepository with SecurityDbContext
    - Implement GetById, GetByNombre, GetAll methods
    - Implement Create and Update methods
    - _Requirements: 22.1, 22.2_
  
  - [x] 5.2 Create UsuarioRepository with SecurityDbContext
    - Implement GetById, GetByEmail, GetByRol methods
    - Implement Create, Update, and Desactivar methods
    - _Requirements: 22.1, 22.2_
  
  - [x] 5.3 Create HojaDeRutaRepository with NegocioDbContext
    - Implement GetById, GetByTecnicoId, GetAll methods
    - Implement Create, Update, and AsignarTecnico methods
    - _Requirements: 22.1_
  
  - [x] 5.4 Create RefreshTokenRepository with SecurityDbContext
    - Implement GetByTokenHash, GetByUsuarioId methods
    - Implement Create and Revoke methods
    - _Requirements: 22.1_
  
  - [ ]* 5.5 Write property tests for repositories
    - **Property 35: Backend UUID Primary Keys**
    - **Property 36: Client-Generated UUID Acceptance**
    - **Property 38: Duplicate UUID Rejection**
    - **Validates: Requirements 9.1, 9.3, 9.5**

- [x] 6. Checkpoint - Ensure database setup is complete
  - Verify all three databases can be created and migrated
  - Verify predefined roles are inserted
  - Ensure all tests pass, ask the user if questions arise.

### Phase 2: Authentication and Authorization

- [x] 7. Implement JWT token services
  - [x] 7.1 Create JwtTokenService for token generation
    - Implement GenerateAccessToken (15-minute expiration)
    - Implement GenerateRefreshToken (90-day expiration)
    - Include userId, roleId, roleName, email, exp, iat in JWT payload
    - _Requirements: 2.1, 2.10, 14.1, 14.7_
  
  - [x] 7.2 Create PasswordHashingService using bcrypt
    - Implement Hash method with work factor 12
    - Implement Verify method for password comparison
    - _Requirements: 10.2, 14.2_
  
  - [ ]* 7.3 Write property tests for authentication services
    - **Property 6: Dual Token Generation**
    - **Property 12: JWT Role-Based Payload**
    - **Property 40: Password Hashing**
    - **Validates: Requirements 2.1, 2.10, 10.2, 14.1, 14.2, 14.7**

- [x] 8. Implement authentication use cases
  - [x] 8.1 Create AutenticarUsuarioUseCase
    - Validate email and password
    - Generate Access Token and Refresh Token
    - Store Refresh Token in database
    - Return both tokens and user info
    - _Requirements: 2.1, 2.9_
  
  - [x] 8.2 Create RefrescarTokenUseCase
    - Validate Refresh Token (not expired, not revoked)
    - Generate new Access Token and Refresh Token
    - Store new Refresh Token and revoke old one
    - _Requirements: 2.3, 2.5_
  
  - [x] 8.3 Create CerrarSesionUseCase
    - Revoke Refresh Token
    - Add token to revoked tokens list
    - _Requirements: 14.5_
  
  - [ ]* 8.4 Write property tests for authentication use cases
    - **Property 8: Automatic Token Refresh**
    - **Property 10: Token Revocation on User Deactivation**
    - **Property 52: Refresh Token Revocation List**
    - **Validates: Requirements 2.3, 2.5, 2.7, 14.5**

- [x] 9. Implement authentication API endpoints
  - [x] 9.1 Create AuthController with login endpoint
    - POST /api/v1/auth/login
    - Validate request body
    - Call AutenticarUsuarioUseCase
    - Return tokens and user info
    - _Requirements: 2.1_
  
  - [x] 9.2 Create refresh endpoint
    - POST /api/v1/auth/refresh
    - Validate Refresh Token
    - Call RefrescarTokenUseCase
    - Return new tokens
    - _Requirements: 2.3_
  
  - [x] 9.3 Create logout endpoint
    - POST /api/v1/auth/logout
    - Call CerrarSesionUseCase
    - Return success response
    - _Requirements: 14.5_

- [x] 10. Implement JWT authentication middleware
  - [x] 10.1 Create JWT validation middleware
    - Extract and validate Access Token from Authorization header
    - Verify token signature and expiration
    - Extract user claims (userId, roleId, roleName)
    - Attach user info to request context
    - _Requirements: 14.1_
  
  - [x] 10.2 Create role-based authorization middleware
    - Check user role against endpoint requirements
    - Return 403 Forbidden for unauthorized access
    - _Requirements: 14.3_
  
  - [x] 10.3 Create rate limiting middleware for auth endpoints
    - Limit to 5 attempts per minute per IP
    - Return 429 Too Many Requests when exceeded
    - _Requirements: 14.4_
  
  - [ ]* 10.4 Write property tests for authorization
    - **Property 50: Role-Based Authorization**
    - **Property 51: Auth Endpoint Rate Limiting**
    - **Validates: Requirements 14.3, 14.4**

- [x] 11. Checkpoint - Ensure authentication is working
  - Test login with valid credentials
  - Test token refresh flow
  - Test logout and token revocation
  - Ensure all tests pass, ask the user if questions arise.

### Phase 3: Hoja de Ruta Management

- [x] 12. Implement Hoja de Ruta use cases
  - [x] 12.1 Create CrearHojaDeRutaUseCase
    - Validate all required fields
    - Validate fecha >= today
    - Accept UUID from client
    - Create HojaDeRuta entity
    - Persist to Negocio database
    - _Requirements: 6.1, 6.2, 6.3, 22.3_
  
  - [x] 12.2 Create AsignarTecnicoUseCase
    - Validate técnico exists (cross-database check)
    - Update HojaDeRuta with tecnicoId
    - Change estado to "asignada"
    - _Requirements: 7.2, 7.3, 22.2_
  
  - [x] 12.2.5 Create ModificarHojaDeRutaUseCase
    - Validate hoja de ruta exists
    - Support modifying fecha (validate >= today)
    - Support modifying técnico assignment (assign, reassign, unassign)
    - Support adding new services with UUID from client
    - Support modifying existing services
    - Support deleting services (validate at least one remains)
    - Support reordering services
    - Validate técnico exists and is active (cross-database check)
    - Update HojaDeRuta aggregate maintaining consistency
    - _Requirements: 6.5.1, 6.5.2, 6.5.3, 6.5.4, 6.5.5, 6.5.6, 6.5.7, 6.5.8, 6.5.9, 6.5.10, 6.5.11_
  
  - [x] 12.3 Create ObtenerHojasDeRutaPorTecnicoUseCase
    - Query hojas by tecnicoId
    - Return filtered list
    - _Requirements: 3.1_
  
  - [x] 12.4 Create ObtenerTodasHojasDeRutaUseCase
    - Query all hojas (for administrators)
    - Support optional tecnicoId filter
    - _Requirements: 3.1_
  
  - [ ]* 12.5 Write property tests for Hoja de Ruta use cases
    - **Property 21: Required Field Validation**
    - **Property 22: UUID Assignment on Creation**
    - **Property 23: Successful Creation Persistence**
    - **Property 25: Técnico Assignment Update**
    - **Property 62: Cross-Database Reference Validation**
    - **Validates: Requirements 6.1, 6.2, 6.3, 7.2, 7.3, 22.2, 22.3**

- [x] 13. Implement Hoja de Ruta API endpoints
  - [x] 13.1 Create HojasDeRutaController with GET endpoint
    - GET /api/v1/hojas-ruta
    - Support optional tecnicoId query parameter
    - Require authentication
    - Filter by técnico for técnico role, show all for admin role
    - _Requirements: 3.1, 3.2_
  
  - [x] 13.2 Create POST endpoint for creating hojas
    - POST /api/v1/hojas-ruta
    - Validate request body
    - Accept UUID from client
    - Call CrearHojaDeRutaUseCase
    - Return 201 Created with created hoja
    - _Requirements: 6.1, 6.2, 6.3_
  
  - [x] 13.3 Create PUT endpoint for assigning técnico
    - PUT /api/v1/hojas-ruta/{id}/asignar
    - Validate técnico exists
    - Call AsignarTecnicoUseCase
    - Return 200 OK
    - _Requirements: 7.2, 7.3_
  
  - [x] 13.3.5 Create PUT endpoint for modifying hojas
    - PUT /api/v1/hojas-ruta/{id}
    - Validate request body
    - Call ModificarHojaDeRutaUseCase
    - Support modifying fecha, técnico, and services (add, modify, delete, reorder)
    - Return 200 OK with updated hoja
    - _Requirements: 6.5.1, 6.5.2, 6.5.3, 6.5.4, 6.5.5, 6.5.6, 6.5.7_
  
  - [ ]* 13.4 Write property tests for API endpoints
    - **Property 13: Técnico-Specific Hoja Filtering**
    - **Property 24: Field-Specific Validation Errors**
    - **Property 27: Hoja Reassignment**
    - **Property 37: UUID Format Validation**
    - **Validates: Requirements 3.1, 6.4, 7.5, 9.4, 13.3**

- [x] 14. Implement Usuario management use cases
  - [x] 14.1 Create CrearUsuarioUseCase
    - Validate email uniqueness
    - Hash password with bcrypt
    - Create Usuario entity
    - Persist to Security database
    - _Requirements: 10.1, 10.2_
  
  - [x] 14.2 Create ActualizarUsuarioUseCase
    - Update only provided fields
    - Validate email uniqueness if changed
    - _Requirements: 10.3_
  
  - [x] 14.3 Create DesactivarUsuarioUseCase
    - Set activo = false (soft delete)
    - Revoke all user's Refresh Tokens
    - _Requirements: 10.4, 2.7_
  
  - [x] 14.4 Create ObtenerUsuariosPorRolUseCase
    - Query usuarios by rol name
    - Return filtered list
    - _Requirements: 10.5_
  
  - [ ]* 14.5 Write property tests for Usuario use cases
    - **Property 39: Email Uniqueness Validation**
    - **Property 41: Partial User Updates**
    - **Property 42: Soft Delete for Users**
    - **Property 43: User Role Filtering**
    - **Validates: Requirements 10.1, 10.3, 10.4, 10.5**

- [x] 15. Implement Usuario API endpoints
  - [x] 15.1 Create UsuariosController with GET endpoint
    - GET /api/v1/usuarios
    - Support optional rolNombre query parameter
    - Require admin role
    - _Requirements: 10.5_
  
  - [x] 15.2 Create POST endpoint for creating usuarios
    - POST /api/v1/usuarios
    - Validate request body
    - Call CrearUsuarioUseCase
    - Return 201 Created
    - _Requirements: 10.1, 10.2_
  
  - [x] 15.3 Create PUT endpoint for updating usuarios
    - PUT /api/v1/usuarios/{id}
    - Call ActualizarUsuarioUseCase
    - Return 200 OK
    - _Requirements: 10.3_
  
  - [x] 15.4 Create GET endpoint for roles
    - GET /api/v1/roles
    - Return list of all roles
    - _Requirements: 22.6_

- [x] 16. Implement error handling and logging
  - [x] 16.1 Create global exception handling middleware
    - Catch all unhandled exceptions
    - Return standardized error response format
    - Log errors with context (timestamp, userId, operation, stack trace)
    - _Requirements: 13.4_
  
  - [x] 16.2 Create validation error handler
    - Return field-specific error messages
    - Use standardized error format
    - _Requirements: 6.4, 13.3_
  
  - [x] 16.3 Implement transient failure retry logic
    - Retry database operations on transient failures
    - Use exponential backoff (100ms, 200ms, 400ms, max 5s)
    - Maximum 3 attempts
    - _Requirements: 13.5_
  
  - [ ]* 16.4 Write property tests for error handling
    - **Property 47: Offline Mode Activation on Backend Failure**
    - **Property 48: Error Logging with Context**
    - **Property 49: Transient Failure Retry**
    - **Validates: Requirements 13.2, 13.4, 13.5**

- [x] 17. Implement API versioning and health check
  - [x] 17.1 Add version prefix to all routes (/api/v1/)
    - Configure route prefix in Startup
    - _Requirements: 24.1_
  
  - [x] 17.2 Add X-API-Version header to all responses
    - Create middleware to add version header
    - _Requirements: 24.2_
  
  - [x] 17.3 Validate X-Client-Version header in requests
    - Check client version compatibility
    - Return 426 Upgrade Required for obsolete versions
    - _Requirements: 24.3, 24.6_
  
  - [x] 17.4 Create health check endpoint
    - GET /api/health
    - Return status and version
    - _Requirements: 23.8_
  
  - [ ]* 17.5 Write property tests for API versioning
    - **Property 68: API Version in URL**
    - **Property 69: API Version Response Header**
    - **Property 70: Client Version Request Header**
    - **Property 71: Obsolete Version Rejection**
    - **Validates: Requirements 24.1, 24.2, 24.3, 24.6**

- [x] 18. Checkpoint - Ensure Backend API is complete
  - Test all endpoints with Postman or similar tool
  - Verify authentication and authorization work correctly
  - Verify all CRUD operations for Hojas de Ruta and Usuarios
  - Ensure all tests pass, ask the user if questions arise.

### Phase 4: PWA Mobile - Offline-First Foundation

- [ ] 19. Set up PWA Mobile project structure
  - Create React + TypeScript project with Vite
  - Configure PWA manifest and service worker
  - Set up folder structure: components, services, hooks, stores, types
  - Install dependencies: React Router, IndexedDB wrapper (idb), UUID library
  - _Requirements: 11.2_

- [ ] 20. Implement IndexedDB schema and service
  - [ ] 20.1 Create IndexedDB database initialization
    - Define HojaDeRutaLocal object store with indexes
    - Define AuthTokens object store
    - Define AppConfig object store
    - Create indexes on tecnicoId, fecha, syncStatus
    - _Requirements: 12.2_
  
  - [ ] 20.2 Create IndexedDB service for Hojas de Ruta
    - Implement saveHoja, getHoja, getHojasByTecnico methods
    - Implement updateSyncStatus method
    - Implement deleteOldHojas method (>90 days, SYNCED only)
    - _Requirements: 4.1, 12.5, 12.6_
  
  - [ ] 20.3 Create IndexedDB service for authentication
    - Implement saveTokens, getTokens, clearTokens methods
    - _Requirements: 2.2_
  
  - [ ] 20.4 Create IndexedDB service for app configuration
    - Implement saveConfig, getConfig methods
    - Store endpoint mode (local/remote) and URLs
    - _Requirements: 23.4_
  
  - [ ]* 20.5 Write property tests for IndexedDB services
    - **Property 2: Offline Data Persistence with Sync Status**
    - **Property 7: Token Storage in IndexedDB**
    - **Property 45: Old Data Cleanup**
    - **Property 46: PENDING_SYNC Data Preservation**
    - **Property 66: Endpoint Configuration Persistence**
    - **Validates: Requirements 1.2, 2.2, 4.1, 12.2, 12.5, 12.6, 23.4**

- [ ] 21. Implement API client with offline detection
  - [ ] 21.1 Create API client service
    - Implement request wrapper with authentication headers
    - Add X-Client-Version header to all requests
    - Handle Access Token expiration and automatic refresh
    - _Requirements: 2.3, 24.3_
  
  - [ ] 21.2 Create network detection service
    - Detect online/offline status
    - Emit events on status change
    - _Requirements: 1.1, 13.1_
  
  - [ ] 21.3 Create endpoint configuration service
    - Support local mode (direct IP) and remote mode (Gateway)
    - Load configuration from IndexedDB
    - Provide connection test functionality
    - _Requirements: 23.2, 23.3, 23.5_
  
  - [ ]* 21.4 Write property tests for API client
    - **Property 8: Automatic Token Refresh**
    - **Property 14: Online Data Source Selection**
    - **Property 15: Offline Data Source Selection**
    - **Property 65: Connection Mode Support**
    - **Validates: Requirements 2.3, 2.5, 3.2, 3.3, 23.3**

- [ ] 22. Implement authentication flow in PWA Mobile
  - [ ] 22.1 Create login screen component
    - Email and password input fields
    - Login button with loading state
    - Error message display
    - _Requirements: 2.1, 2.9_
  
  - [ ] 22.2 Create authentication service
    - Implement login method (call Backend API)
    - Store tokens in IndexedDB on success
    - Handle invalid credentials error
    - _Requirements: 2.1, 2.2, 2.9_
  
  - [ ] 22.3 Create authentication context/store
    - Store current user info
    - Provide authentication state to components
    - Handle token refresh automatically
    - _Requirements: 2.3, 2.5, 2.8_
  
  - [ ] 22.4 Create logout functionality
    - Clear tokens from IndexedDB
    - Call logout endpoint
    - Redirect to login screen
    - _Requirements: 2.8_
  
  - [ ]* 22.5 Write property tests for authentication
    - **Property 9: Offline Operation with Expired Access Token**
    - **Property 11: Session Persistence Across Restarts**
    - **Property 53: No Plain Text Password Storage**
    - **Validates: Requirements 2.4, 2.8, 14.6**

- [ ] 23. Implement Hoja de Ruta list screen
  - [ ] 23.1 Create Hoja de Ruta list component
    - Display list of hojas assigned to técnico
    - Show fecha, clienteNombre, clienteDireccion, tipoEquipo
    - Show offline availability indicator
    - Show sync status indicator
    - _Requirements: 3.1, 3.4, 4.5, 8.10_
  
  - [ ] 23.2 Create Hoja de Ruta service
    - Implement fetchHojas method (online: API, offline: IndexedDB)
    - Implement downloadHoja method (save to IndexedDB)
    - Filter hojas by current técnico
    - _Requirements: 3.1, 3.2, 3.3, 4.1_
  
  - [ ] 23.3 Implement empty state
    - Show message when no hojas are assigned
    - _Requirements: 3.5_
  
  - [ ]* 23.4 Write property tests for Hoja de Ruta display
    - **Property 13: Técnico-Specific Hoja Filtering**
    - **Property 16: Hoja de Ruta Display Completeness**
    - **Property 17: Download Marks Offline Availability**
    - **Property 18: Related Data Download**
    - **Property 34: Sync Status Visual Indicator**
    - **Validates: Requirements 3.1, 3.4, 4.2, 4.4, 4.5, 8.10**

- [ ] 24. Implement synchronization service
  - [ ] 24.1 Create sync service with bidirectional logic
    - Implement pull phase (Backend → Client)
    - Implement push phase (Client → Backend) - architecture only, no data to push in MVP
    - Trigger sync automatically on connection
    - _Requirements: 1.3, 8.1, 8.2_
  
  - [ ] 24.2 Implement sync conflict resolution
    - Backend wins on conflicts (same UUID, different data)
    - Update local data to match Backend
    - _Requirements: 1.5, 8.6_
  
  - [ ] 24.3 Implement sync retry with exponential backoff
    - Retry failed syncs with delays: 1s, 2s, 4s, 8s, max 60s
    - Maintain PENDING_SYNC status on failure
    - Update to SYNCED on success
    - _Requirements: 8.7, 8.8_
  
  - [ ]* 24.4 Write property tests for synchronization
    - **Property 3: Automatic Sync Trigger on Connection**
    - **Property 5: Backend as Source of Truth**
    - **Property 28: Sync Phase Ordering**
    - **Property 29: PENDING_SYNC Timestamp Ordering**
    - **Property 30: UUID Existence Check Before Insert**
    - **Property 31: Idempotent Sync Operations**
    - **Property 32: Sync Success Status Update**
    - **Property 33: Sync Failure Retry with Backoff**
    - **Validates: Requirements 1.3, 1.5, 8.1, 8.2, 8.3, 8.4, 8.5, 8.7, 8.8**

- [ ] 25. Implement configuration screen
  - [ ] 25.1 Create configuration screen component
    - Radio buttons for Local/Remote mode
    - Input field for local endpoint (IP:port)
    - Display remote endpoint (read-only)
    - "Test Connection" button
    - Save button
    - _Requirements: 23.2, 23.3_
  
  - [ ] 25.2 Implement connection test functionality
    - Call /api/health endpoint
    - Show success/error message
    - Provide troubleshooting suggestions on error
    - _Requirements: 23.5, 23.6_
  
  - [ ] 25.3 Implement mode switching
    - Preserve offline data when switching modes
    - Update endpoint configuration in IndexedDB
    - _Requirements: 23.7_
  
  - [ ]* 25.4 Write property tests for configuration
    - **Property 67: Mode Switching Data Preservation**
    - **Validates: Requirements 23.7**

- [ ] 26. Implement offline resilience
  - [ ] 26.1 Create offline mode indicator
    - Show banner when offline
    - Update on network status change
    - _Requirements: 13.1_
  
  - [ ] 26.2 Handle network errors gracefully
    - Show clear error messages
    - Continue operating with cached data
    - _Requirements: 13.1, 13.2_
  
  - [ ]* 26.3 Write property tests for offline resilience
    - **Property 1: Offline Resilience**
    - **Validates: Requirements 1.1, 5.2, 13.1, 13.2**

- [ ] 27. Checkpoint - Ensure PWA Mobile is functional
  - Test login and token refresh
  - Test viewing hojas online and offline
  - Test downloading hojas for offline access
  - Test synchronization when connection is restored
  - Test configuration and mode switching
  - Ensure all tests pass, ask the user if questions arise.

### Phase 5: PWA Desktop - Administration Interface

- [ ] 28. Set up PWA Desktop project structure
  - Create React + TypeScript project with Vite
  - Configure PWA manifest and service worker
  - Set up folder structure: components, services, hooks, stores, types
  - Install dependencies: React Router, IndexedDB wrapper (idb), UUID library
  - _Requirements: 11.3_

- [ ] 29. Implement IndexedDB schema and service for PWA Desktop
  - [ ] 29.1 Create IndexedDB database initialization
    - Define UsuarioCache object store with indexes
    - Define HojaDeRutaCache object store with indexes
    - Define AuthTokens object store
    - _Requirements: 12.3_
  
  - [ ] 29.2 Create IndexedDB service for caching
    - Implement saveUsuarios, getUsuarios methods
    - Implement saveHojas, getHojas methods
    - Implement saveTokens, getTokens methods
    - _Requirements: 5.4, 12.3_
  
  - [ ]* 29.3 Write property tests for caching
    - **Property 19: Desktop Cached Data Access**
    - **Validates: Requirements 5.4, 12.3**

- [ ] 30. Implement API client for PWA Desktop
  - [ ] 30.1 Create API client service with localhost endpoint
    - Configure fixed endpoint: http://127.0.0.1:5000
    - Implement request wrapper with authentication headers
    - Add X-Client-Version header
    - Handle token refresh
    - _Requirements: 1.6, 5.1, 23.1_
  
  - [ ] 30.2 Create Backend availability detection
    - Detect when Backend is running/stopped
    - Show appropriate UI state
    - _Requirements: 5.3, 5.6_
  
  - [ ]* 30.3 Write property tests for Backend detection
    - **Property 20: Backend Reconnection Detection**
    - **Validates: Requirements 5.6**

- [ ] 31. Implement authentication flow in PWA Desktop
  - [ ] 31.1 Create login screen component
    - Email and password input fields
    - Login button with loading state
    - Error message display
    - _Requirements: 2.1_
  
  - [ ] 31.2 Create authentication service
    - Implement login method (call Backend API via localhost)
    - Store tokens in IndexedDB
    - Handle authentication errors
    - _Requirements: 2.1, 2.2_
  
  - [ ] 31.3 Create authentication context/store
    - Store current user info
    - Provide authentication state
    - Handle token refresh
    - _Requirements: 2.3, 2.8_

- [ ] 32. Implement Hoja de Ruta creation screen
  - [ ] 32.1 Create Hoja de Ruta form component
    - Input fields: fecha, clienteNombre, clienteDireccion, clienteTelefono
    - Input fields: rangoHorario, tipoEquipo, marca, modelo
    - Checkbox: enGarantia
    - Textarea: defectoManifestado
    - Submit button
    - _Requirements: 6.5_
  
  - [ ] 32.2 Implement form validation
    - Validate all required fields
    - Validate fecha >= today
    - Show field-specific error messages
    - _Requirements: 6.1, 6.4_
  
  - [ ] 32.3 Implement Hoja de Ruta creation service
    - Generate UUID for new hoja
    - Call Backend API to create hoja
    - Handle success and error responses
    - _Requirements: 6.2, 6.3_
  
  - [ ]* 32.4 Write property tests for Hoja creation
    - **Property 4: UUID Generation for All Entities**
    - **Validates: Requirements 1.4, 9.2**

- [ ] 33. Implement Hoja de Ruta list and assignment screen
  - [ ] 33.1 Create Hoja de Ruta list component
    - Display all hojas (admin view)
    - Show fecha, clienteNombre, técnico assigned, estado
    - Filter by técnico (optional)
    - _Requirements: 7.1_
  
  - [ ] 33.2 Create técnico selection component
    - Display list of técnicos
    - Show current workload (count of assigned hojas)
    - Allow selection for assignment
    - _Requirements: 7.1, 7.4_
  
  - [ ] 33.3 Implement assignment service
    - Call Backend API to assign técnico
    - Update hoja estado to "asignada"
    - Allow reassignment to different técnico
    - _Requirements: 7.2, 7.3, 7.5_
  
  - [ ]* 33.4 Write property tests for assignment
    - **Property 26: Técnico Workload Display**
    - **Validates: Requirements 7.4**

- [ ] 34. Implement Usuario management screen
  - [ ] 34.1 Create Usuario list component
    - Display all usuarios
    - Show email, nombre, apellido, rol, activo status
    - Filter by rol (Técnico/Administrador)
    - _Requirements: 10.5_
  
  - [ ] 34.2 Create Usuario creation form
    - Input fields: email, password, nombre, apellido
    - Dropdown: rol selection
    - Submit button
    - _Requirements: 10.1, 10.2_
  
  - [ ] 34.3 Create Usuario edit form
    - Input fields: nombre, apellido
    - Checkbox: activo status
    - Submit button
    - _Requirements: 10.3, 10.4_
  
  - [ ] 34.4 Implement Usuario service
    - Implement createUsuario, updateUsuario, deactivateUsuario methods
    - Call Backend API endpoints
    - Handle validation errors
    - _Requirements: 10.1, 10.2, 10.3, 10.4_

- [ ] 35. Implement offline mode for PWA Desktop
  - [ ] 35.1 Create offline mode indicator
    - Show banner when Backend is stopped
    - Show read-only mode message
    - _Requirements: 5.3_
  
  - [ ] 35.2 Handle Backend unavailability
    - Show cached data in read-only mode
    - Disable write operations
    - Show error message for write attempts
    - _Requirements: 5.3, 5.5_

- [ ] 36. Checkpoint - Ensure PWA Desktop is functional
  - Test login and authentication
  - Test creating Hojas de Ruta
  - Test assigning técnicos
  - Test managing usuarios
  - Test offline mode with Backend stopped
  - Ensure all tests pass, ask the user if questions arise.

### Phase 6: Cloud Infrastructure - Gateway and Agent

- [ ] 37. Set up API Gateway Cloud project (Cloudflare Workers)
  - Create Cloudflare Workers project with TypeScript
  - Set up folder structure: handlers, services, types
  - Configure Wrangler for deployment
  - _Requirements: 19.2, 19.13_

- [ ] 38. Implement WebSocket connection handling in Gateway
  - [ ] 38.1 Create WebSocket server for Agent connections
    - Accept WSS connections from Agents
    - Handle handshake with tenant_id and tenant_secret
    - Maintain active connections map (tenant_id → WebSocket)
    - _Requirements: 19.3, 20.1, 20.4_
  
  - [ ] 38.2 Implement Agent authentication
    - Validate tenant_id and tenant_secret
    - Reject invalid credentials
    - Send connection confirmation
    - _Requirements: 20.4_
  
  - [ ] 38.3 Implement keep-alive handling
    - Respond to ping messages with pong
    - Close connections without keep-alive after 90 seconds
    - _Requirements: 20.11, 20.12_
  
  - [ ]* 38.4 Write property tests for WebSocket handling
    - **Property 58: Bidirectional WebSocket Communication**
    - **Property 59: Agent Authentication**
    - **Validates: Requirements 20.2, 20.4**

- [ ] 39. Implement request routing in Gateway
  - [ ] 39.1 Create HTTPS endpoint for client requests
    - Accept requests from PWA Mobile
    - Extract tenant_id from request (header or subdomain)
    - Validate Access Token JWT
    - _Requirements: 19.1, 19.8, 19.12_
  
  - [ ] 39.2 Implement request relay to Agent
    - Look up WebSocket connection by tenant_id
    - Forward request to Agent via WebSocket
    - Wait for response from Agent
    - Return response to client
    - _Requirements: 19.4, 19.5_
  
  - [ ] 39.3 Implement multi-tenant routing
    - Support multiple simultaneous Backend connections
    - Route requests to correct Backend by tenant_id
    - _Requirements: 19.7, 20.5_
  
  - [ ] 39.4 Handle disconnected Agents
    - Return 503 Service Unavailable if Agent not connected
    - Return 504 Gateway Timeout if Agent doesn't respond
    - _Requirements: 19.6_
  
  - [ ]* 39.5 Write property tests for routing
    - **Property 54: Gateway Request Routing**
    - **Property 55: Gateway Stateless Relay**
    - **Property 57: Multi-Tenant Routing**
    - **Validates: Requirements 19.4, 19.5, 19.7**

- [ ] 40. Set up Connectivity Agent project
  - Create .NET 8 console application or Windows Service
  - Set up folder structure: services, models, configuration
  - Install dependencies: WebSocket client, HTTP client
  - _Requirements: 21.1_

- [ ] 41. Implement Agent WebSocket client
  - [ ] 41.1 Create WebSocket connection service
    - Connect to Gateway WSS endpoint
    - Send handshake with tenant_id and tenant_secret
    - Handle connection confirmation
    - _Requirements: 20.1, 20.4_
  
  - [ ] 41.2 Implement keep-alive mechanism
    - Send ping every 30 seconds
    - Handle pong responses
    - _Requirements: 20.11_
  
  - [ ] 41.3 Implement reconnection with exponential backoff
    - Detect disconnections
    - Retry with delays: 5s, 10s, 20s, 40s, max 5min
    - Continue retrying indefinitely
    - _Requirements: 19.6, 20.6_
  
  - [ ]* 41.4 Write property tests for reconnection
    - **Property 56: Agent Reconnection with Backoff**
    - **Validates: Requirements 19.6, 20.6**

- [ ] 42. Implement request proxying in Agent
  - [ ] 42.1 Create request handler
    - Receive requests from Gateway via WebSocket
    - Parse request (method, path, headers, body)
    - _Requirements: 20.2, 20.6_
  
  - [ ] 42.2 Implement Backend proxy
    - Forward request to Backend via HTTP (localhost:5000)
    - Wait for Backend response
    - Handle Backend unavailability (return 503)
    - _Requirements: 20.6, 21.13_
  
  - [ ] 42.3 Send response back to Gateway
    - Format response (statusCode, headers, body)
    - Send via WebSocket to Gateway
    - _Requirements: 20.2_

- [ ] 43. Implement Agent configuration and health check
  - [ ] 43.1 Create configuration file support
    - Load config from JSON file
    - Support tenant_id, tenant_secret, gateway_url, backend_url
    - Support reconnection backoff settings
    - _Requirements: 21.8_
  
  - [ ] 43.2 Implement logging
    - Log connections, disconnections, errors, requests
    - Write to file and console
    - _Requirements: 21.9_
  
  - [ ] 43.3 Create local health check endpoint
    - Expose HTTP endpoint on localhost:9000/health
    - Return connection status and stats
    - _Requirements: 21.12_
  
  - [ ] 43.4 Package Agent as Windows Service / Linux daemon
    - Create installer or systemd service file
    - Allow start/stop independently of Backend
    - _Requirements: 21.1, 21.10, 21.11_

- [ ] 44. Implement end-to-end connectivity testing
  - [ ] 44.1 Test Agent → Gateway connection
    - Verify handshake and authentication
    - Verify keep-alive mechanism
    - _Requirements: 20.1, 20.4, 20.11_
  
  - [ ] 44.2 Test PWA Mobile → Gateway → Agent → Backend flow
    - Send request from PWA Mobile
    - Verify routing through Gateway
    - Verify proxying through Agent
    - Verify response from Backend
    - _Requirements: 19.4, 19.9, 20.2_
  
  - [ ] 44.3 Test reconnection scenarios
    - Disconnect Agent and verify reconnection
    - Disconnect Gateway and verify Agent reconnects
    - _Requirements: 19.6, 20.6_
  
  - [ ]* 44.4 Write integration tests for full flow
    - Test complete request/response cycle
    - Test multi-tenant routing
    - Test error scenarios (Backend down, Agent disconnected)

- [ ] 45. Checkpoint - Ensure cloud infrastructure is working
  - Test Agent connects to Gateway successfully
  - Test PWA Mobile can reach Backend via Gateway
  - Test reconnection after disconnections
  - Test multi-tenant routing with multiple Agents
  - Ensure all tests pass, ask the user if questions arise.

### Phase 7: Integration and Final Testing

- [ ] 46. Implement cross-component integration
  - [ ] 46.1 Test PWA Mobile with Backend (local mode)
    - Configure PWA Mobile for local endpoint
    - Test authentication, hojas list, download
    - _Requirements: 18.7, 23.3_
  
  - [ ] 46.2 Test PWA Mobile with Backend (remote mode via Gateway)
    - Configure PWA Mobile for remote endpoint
    - Test authentication, hojas list, download
    - _Requirements: 18.7, 19.9, 23.3_
  
  - [ ] 46.3 Test PWA Desktop with Backend (localhost)
    - Test authentication, create hojas, assign técnicos
    - Test usuario management
    - _Requirements: 1.6, 5.1, 18.6_
  
  - [ ] 46.4 Test offline scenarios
    - Test PWA Mobile offline operation
    - Test PWA Desktop with Backend stopped
    - Test synchronization when connection restored
    - _Requirements: 1.1, 5.2, 5.3, 8.1_

- [ ] 47. Implement deployment and installation
  - [ ] 47.1 Create Backend installer
    - Package Backend as executable or Docker container
    - Include database migration scripts
    - Include Agent as optional component
    - Generate tenant_id and tenant_secret during installation
    - _Requirements: 18.2, 21.11_
  
  - [ ] 47.2 Create database setup script
    - Generate database names from company name (slug)
    - Create three databases with proper naming convention
    - Apply initial migrations
    - Insert predefined roles
    - _Requirements: 17.4, 17.5, 17.6, 17.9_
  
  - [ ] 47.3 Create PWA build and deployment scripts
    - Build PWA Mobile for production
    - Build PWA Desktop for production
    - Configure service workers for offline support
    - _Requirements: 11.2, 11.3_
  
  - [ ] 47.4 Create Gateway deployment script
    - Deploy to Cloudflare Workers
    - Configure environment variables
    - _Requirements: 19.13_

- [ ] 48. Perform comprehensive property-based testing
  - [ ]* 48.1 Run all Backend property tests
    - Verify all 71 properties pass with 100+ iterations
    - Fix any failures
    - _Requirements: All requirements_
  
  - [ ]* 48.2 Run all PWA Mobile property tests
    - Verify offline-first properties
    - Verify synchronization properties
    - Fix any failures
    - _Requirements: 1.1-1.7, 2.1-2.10, 3.1-3.5, 4.1-4.5, 8.1-8.10_
  
  - [ ]* 48.3 Run all PWA Desktop property tests
    - Verify caching properties
    - Verify localhost communication properties
    - Fix any failures
    - _Requirements: 5.1-5.6, 6.1-6.5, 7.1-7.5, 10.1-10.5_
  
  - [ ]* 48.4 Run all Gateway/Agent property tests
    - Verify routing properties
    - Verify reconnection properties
    - Fix any failures
    - _Requirements: 19.1-19.13, 20.1-20.12, 21.1-21.13_

- [ ] 49. Create documentation
  - [ ] 49.1 Create API documentation
    - Document all endpoints with examples
    - Document authentication flow
    - Document error responses
    - _Requirements: 11.5_
  
  - [ ] 49.2 Create installation guide
    - Document Backend installation steps
    - Document database setup
    - Document Agent configuration
    - Document PWA deployment
    - _Requirements: 18.2_
  
  - [ ] 49.3 Create user guides
    - Document PWA Mobile usage for técnicos
    - Document PWA Desktop usage for administrators
    - Document offline operation
    - _Requirements: 11.2, 11.3_
  
  - [ ] 49.4 Create CHANGELOG.md
    - Document initial v1.0.0 release
    - Document API version and breaking changes policy
    - _Requirements: 24.7_

- [ ] 50. Final checkpoint - System ready for deployment
  - All components build successfully
  - All property tests pass (100+ iterations each)
  - All integration tests pass
  - Documentation is complete
  - Installation process is tested
  - Ensure all tests pass, ask the user if questions arise.

## Notes

- Tasks marked with `*` are optional property-based tests that can be skipped for faster MVP
- Each task references specific requirements for traceability
- Checkpoints ensure incremental validation at key milestones
- Property tests validate universal correctness properties (71 total)
- Unit tests validate specific examples and edge cases
- The system uses three separate PostgreSQL databases (Master, Security, Negocio)
- Backend follows Clean Architecture with clear layer separation
- PWAs use IndexedDB for offline storage and operate offline-first
- Cloud infrastructure uses WebSocket reverse tunnel for secure remote access
- All entities use UUID for conflict-free synchronization
