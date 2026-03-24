# Requirements Document - RepApp Architecture

## Introduction

RepApp es un sistema de gestión de reparaciones con arquitectura offline-first diseñado para técnicos de campo y administradores. El sistema consta de cuatro componentes principales: un backend on-premise (ASP.NET Core .NET 8 con PostgreSQL), una PWA Mobile offline-first (React + TypeScript) para técnicos, una PWA Desktop offline-capable (React + TypeScript) para administración, y una infraestructura cloud (API Gateway + Agente de Conectividad) para acceso remoto seguro. La característica distintiva del sistema es su capacidad de operar completamente offline tanto en dispositivos móviles como en desktop, con sincronización bidireccional eventual cuando se recupera la conexión.

**Alcance del MVP:**
- Gestión completa de Hojas de Ruta (creación, asignación, visualización, descarga offline)
- Autenticación persistente con sesión de larga duración
- Infraestructura completa de conectividad (API Gateway Cloud + Reverse Tunnel + Agente)
- Arquitectura bidireccional preparada para sincronización futura
- NO incluye: Órdenes de reparación, facturación, stock, reportes (Fase 2)

## Glossary

- **Backend**: Servidor on-premise ASP.NET Core .NET 8 con PostgreSQL que actúa como fuente de verdad final
- **PWA_Mobile**: Progressive Web App para técnicos que opera offline-first con IndexedDB
- **PWA_Desktop**: Progressive Web App para administradores que opera offline-capable (corre en la misma PC que el Backend)
- **Hoja_de_Ruta**: Documento que contiene las tareas asignadas a un técnico para un período específico
- **Orden**: Registro de trabajo realizado (reparación, presupuesto o visita) generado por el técnico (Fase 2 - fuera del MVP)
- **Técnico**: Usuario que realiza trabajos de campo y utiliza PWA_Mobile
- **Administrador**: Usuario que gestiona hojas de ruta y técnicos desde PWA_Desktop
- **Sincronización_Eventual**: Proceso bidireccional de sincronización de datos entre PWAs y Backend cuando hay conexión disponible
- **Refresh_Token**: Token JWT de larga duración utilizado para mantener sesiones persistentes sin reautenticación frecuente
- **Access_Token**: Token JWT de corta duración utilizado para autenticar requests a la API
- **API_Gateway_Cloud**: Componente edge en Cloudflare Workers que actúa como punto de entrada único para acceso remoto
- **Agente_de_Conectividad**: Servicio on-premise que establece reverse tunnel hacia el API Gateway Cloud
- **UUID**: Identificador único universal utilizado como clave primaria en todas las entidades
- **IndexedDB**: Base de datos del navegador utilizada para almacenamiento offline en PWA_Mobile
- **PENDING_SYNC**: Estado que indica que un registro está pendiente de sincronización con el Backend

## Requirements

### Requirement 1: Arquitectura Offline-First

**User Story:** Como usuario del sistema (técnico o administrador), quiero trabajar completamente offline sin errores ni interrupciones, para poder realizar mi trabajo sin depender de conectividad constante.

#### Acceptance Criteria

1. WHEN el Backend está apagado o sin conexión, THE PWAs (Mobile y Desktop) SHALL continuar operando sin mostrar errores
2. WHEN un usuario genera o modifica datos offline, THE PWA SHALL almacenarlos en IndexedDB con estado PENDING_SYNC
3. WHEN se recupera la conexión, THE PWA SHALL sincronizar automáticamente los datos pendientes con el Backend de forma bidireccional
4. THE PWAs SHALL utilizar UUID como identificadores para evitar conflictos durante la sincronización
5. WHEN hay conflictos de sincronización, THE Backend SHALL actuar como fuente de verdad final
6. THE PWA_Desktop SHALL poder comunicarse con el Backend mediante localhost/127.0.0.1 cuando ambos corren en la misma PC
7. THE arquitectura SHALL soportar sincronización bidireccional (lectura y escritura) aunque el MVP solo implemente lectura

### Requirement 2: Autenticación y Sesión Persistente (MVP)

**User Story:** Como usuario del sistema, quiero iniciar sesión una sola vez y mantener mi sesión activa indefinidamente, para no tener que autenticarme constantemente incluso cuando trabajo offline.

#### Acceptance Criteria

1. WHEN un usuario ingresa credenciales válidas, THE Sistema SHALL generar un Access Token (corta duración: 15 minutos) y un Refresh Token (larga duración: 90 días)
2. THE PWA SHALL almacenar ambos tokens de forma segura en IndexedDB
3. WHEN el Access Token expira, THE PWA SHALL usar el Refresh Token para obtener un nuevo Access Token automáticamente
4. WHEN el usuario está offline y el Access Token expira, THE PWA SHALL permitir operación offline sin revalidación hasta que se recupere conexión
5. WHEN se recupera conexión y el Refresh Token aún es válido, THE PWA SHALL renovar el Access Token automáticamente
6. WHEN el Refresh Token expira (90 días sin conexión), THE PWA SHALL solicitar reautenticación al usuario
7. WHEN un administrador desactiva un usuario, THE Backend SHALL invalidar todos sus tokens en la próxima validación
8. THE PWA SHALL mantener la sesión activa hasta que el usuario cierre sesión explícitamente o el Refresh Token expire
9. WHEN las credenciales son inválidas, THE PWA SHALL mostrar un mensaje de error descriptivo
10. THE Backend SHALL implementar autenticación basada en JWT con roles (técnico/administrador)

### Requirement 3: Visualización de Hojas de Ruta (MVP)

**User Story:** Como técnico, quiero visualizar las hojas de ruta asignadas a mí, para conocer las tareas que debo realizar.

#### Acceptance Criteria

1. WHEN un técnico accede a la pantalla principal, THE PWA_Mobile SHALL mostrar todas las hojas de ruta asignadas al técnico
2. WHEN hay conexión disponible, THE PWA_Mobile SHALL obtener las hojas de ruta desde el Backend
3. WHEN está offline, THE PWA_Mobile SHALL mostrar las hojas de ruta almacenadas en IndexedDB
4. THE PWA_Mobile SHALL mostrar información relevante de cada hoja de ruta (fecha, cliente, dirección, tipo de trabajo)
5. WHEN no hay hojas de ruta asignadas, THE PWA_Mobile SHALL mostrar un mensaje indicando que no hay tareas pendientes

### Requirement 4: Descarga Offline de Hojas de Ruta (MVP)

**User Story:** Como técnico, quiero descargar hojas de ruta para acceso offline, para poder trabajar sin conexión a internet.

#### Acceptance Criteria

1. WHEN un técnico selecciona una hoja de ruta para descarga, THE PWA_Mobile SHALL almacenar todos los datos necesarios en IndexedDB
2. WHEN la descarga es exitosa, THE PWA_Mobile SHALL marcar la hoja de ruta como disponible offline
3. WHEN hay un error durante la descarga, THE PWA_Mobile SHALL mostrar un mensaje de error y permitir reintentar
4. THE PWA_Mobile SHALL almacenar datos relacionados (información del cliente, historial relevante) junto con la hoja de ruta
5. WHEN una hoja de ruta ya está descargada, THE PWA_Mobile SHALL indicar visualmente su disponibilidad offline

### Requirement 5: Operación Offline de PWA Desktop (MVP)

**User Story:** Como administrador, quiero que la PWA Desktop funcione offline cuando corre en la misma PC que el Backend, para poder trabajar sin depender de conectividad de red.

#### Acceptance Criteria

1. WHEN la PWA_Desktop y el Backend corren en la misma PC, THE PWA_Desktop SHALL comunicarse mediante localhost (127.0.0.1)
2. WHEN no hay conexión de red externa pero el Backend está corriendo localmente, THE PWA_Desktop SHALL operar normalmente
3. WHEN el Backend local está detenido, THE PWA_Desktop SHALL mostrar datos cacheados en modo solo-lectura
4. THE PWA_Desktop SHALL cachear datos críticos (lista de técnicos, hojas de ruta recientes) en IndexedDB
5. WHEN se intenta una operación de escritura con Backend detenido, THE PWA_Desktop SHALL mostrar mensaje indicando que se requiere Backend activo
6. THE PWA_Desktop SHALL detectar automáticamente cuando el Backend local vuelve a estar disponible

### Requirement 6: Creación de Hojas de Ruta (MVP)

**User Story:** Como administrador, quiero crear hojas de ruta, para planificar el trabajo de los técnicos.

#### Acceptance Criteria

1. WHEN un administrador completa el formulario de hoja de ruta, THE PWA_Desktop SHALL validar todos los campos requeridos
2. WHEN los datos son válidos, THE PWA_Desktop SHALL enviar la hoja de ruta al Backend con un UUID generado
3. WHEN la creación es exitosa, THE Backend SHALL almacenar la hoja de ruta en PostgreSQL
4. WHEN hay un error de validación, THE PWA_Desktop SHALL mostrar mensajes de error específicos por campo
5. THE PWA_Desktop SHALL incluir campos para fecha (esta debe ser igual o posterior a la fecha actual), cliente, dirección, teléfono, rango horario tentativo, tipo de equipo a reparar, marca, modelo, check de garantia (si esta en garantia o no), defecto manifestado por el cliente

### Requirement 6.5: Modificación de Hojas de Ruta (MVP)

**User Story:** Como administrador, quiero modificar hojas de ruta existentes, para ajustar la planificación según cambios en las necesidades del negocio.

#### Acceptance Criteria

1. WHEN un administrador modifica una hoja de ruta, THE Backend SHALL validar que la hoja de ruta existe
2. THE Sistema SHALL permitir modificar la fecha de la hoja de ruta (debe ser igual o posterior a la fecha actual)
3. THE Sistema SHALL permitir modificar la asignación de técnico (asignar, reasignar o desasignar)
4. THE Sistema SHALL permitir agregar nuevos servicios a la hoja de ruta con UUID generado por el cliente
5. THE Sistema SHALL permitir modificar datos de servicios existentes (cliente, dirección, teléfono, equipo, etc.)
6. THE Sistema SHALL permitir eliminar servicios de la hoja de ruta
7. THE Sistema SHALL permitir reordenar servicios dentro de la hoja de ruta
8. WHEN se eliminan servicios, THE Backend SHALL validar que quede al menos un servicio en la hoja de ruta
9. WHEN se modifica la asignación de técnico, THE Backend SHALL validar que el técnico existe y está activo
10. WHEN la modificación es exitosa, THE Backend SHALL actualizar el timestamp updated_at de la hoja de ruta
11. THE Backend SHALL mantener la integridad del agregado HojaDeRuta durante todas las operaciones de modificación

### Requirement 7: Asignación de Técnicos (MVP)

**User Story:** Como administrador, quiero asignar técnicos a hojas de ruta, para distribuir el trabajo entre el equipo.

#### Acceptance Criteria

1. WHEN un administrador selecciona una hoja de ruta, THE PWA_Desktop SHALL mostrar una lista de técnicos disponibles
2. WHEN un administrador asigna un técnico, THE PWA_Desktop SHALL enviar la asignación al Backend
3. WHEN la asignación es exitosa, THE Backend SHALL actualizar la hoja de ruta con el técnico asignado
4. WHEN un técnico ya tiene asignaciones, THE PWA_Desktop SHALL mostrar su carga de trabajo actual
5. THE PWA_Desktop SHALL permitir reasignar hojas de ruta a diferentes técnicos

### Requirement 8: Sincronización Bidireccional Eventual (MVP - Arquitectura)

**User Story:** Como arquitecto del sistema, quiero implementar una arquitectura de sincronización bidireccional desde el MVP, para que el sistema esté preparado para sincronizar tanto lecturas como escrituras en el futuro.

#### Acceptance Criteria

1. WHEN una PWA detecta conexión disponible, THE PWA SHALL iniciar el proceso de sincronización automáticamente
2. THE sincronización SHALL ocurrir en dos fases: primero pull (Backend → Cliente), luego push (Cliente → Backend)
3. WHEN hay registros locales con estado PENDING_SYNC, THE PWA SHALL enviarlos al Backend en orden de timestamp de creación
4. WHEN el Backend recibe un registro con UUID, THE Backend SHALL verificar si el UUID ya existe antes de insertar
5. IF el UUID ya existe y los datos son idénticos, THEN THE Backend SHALL confirmar la sincronización sin error
6. IF el UUID ya existe pero los datos difieren, THEN THE Backend SHALL aplicar estrategia last-write-wins basada en timestamp
7. WHEN la sincronización es exitosa, THE PWA SHALL actualizar el estado del registro a SYNCED y almacenar el timestamp de sincronización
8. WHEN hay un error de sincronización, THE PWA SHALL mantener el estado PENDING_SYNC y reintentar con backoff exponencial (1s, 2s, 4s, 8s, max 60s)
9. THE MVP SHALL implementar solo sincronización de lectura (pull) para Hojas de Ruta, pero la arquitectura SHALL soportar escritura (push) para Fase 2
10. THE PWA SHALL mostrar indicador visual del estado de sincronización (sincronizado, pendiente, sincronizando, error)

### Requirement 9: Modelo de Datos con UUID

**User Story:** Como arquitecto del sistema, quiero utilizar UUID como claves primarias, para evitar conflictos durante la sincronización offline.

#### Acceptance Criteria

1. THE Backend SHALL utilizar UUID como tipo de dato para todas las claves primarias en PostgreSQL
2. THE PWA_Mobile SHALL generar UUID v4 para todas las entidades creadas offline
3. THE Backend SHALL aceptar UUID generados por clientes en operaciones de inserción
4. THE Backend SHALL validar el formato UUID antes de procesar cualquier operación
5. WHEN se detecta un UUID duplicado, THE Backend SHALL rechazar la operación y retornar un error específico

### Requirement 10: Gestión de Usuarios y Técnicos (MVP)

**User Story:** Como administrador, quiero gestionar usuarios y técnicos del sistema, para controlar el acceso y mantener actualizada la información del equipo.

#### Acceptance Criteria

1. WHEN un administrador crea un usuario, THE PWA_Desktop SHALL validar que el email sea único
2. WHEN los datos son válidos, THE Backend SHALL crear el usuario con contraseña hasheada
3. WHEN un administrador edita un usuario, THE Backend SHALL actualizar solo los campos modificados
4. WHEN un administrador desactiva un usuario, THE Backend SHALL marcar el usuario como inactivo sin eliminarlo
5. THE PWA_Desktop SHALL mostrar una lista de todos los usuarios con filtros por rol (técnico/administrador)

### Requirement 11: Arquitectura de Repositorios Separados

**User Story:** Como arquitecto del sistema, quiero mantener repositorios separados para Backend, PWA Mobile y PWA Desktop, para facilitar el desarrollo independiente y el despliegue.

#### Acceptance Criteria

1. THE Backend SHALL residir en un repositorio independiente con su propia estructura de Clean Architecture
2. THE PWA_Mobile SHALL residir en un repositorio independiente con su estructura React + TypeScript
3. THE PWA_Desktop SHALL residir en un repositorio independiente con su estructura React + TypeScript
4. WHEN se realizan cambios en un repositorio, THE Sistema SHALL permitir despliegues independientes de cada componente
5. THE Backend SHALL exponer una API REST documentada que sirva como contrato para ambas PWAs

### Requirement 12: Persistencia y Almacenamiento

**User Story:** Como arquitecto del sistema, quiero definir estrategias claras de persistencia para cada componente, para garantizar la integridad y disponibilidad de los datos.

#### Acceptance Criteria

1. THE Backend SHALL utilizar PostgreSQL como base de datos relacional principal
2. THE PWA_Mobile SHALL utilizar IndexedDB para almacenamiento offline de hojas de ruta, tokens de autenticación y estado de sincronización
3. THE PWA_Desktop SHALL utilizar IndexedDB para cachear datos críticos (técnicos, hojas de ruta) y almacenar tokens de autenticación
4. THE Backend SHALL implementar migraciones de base de datos versionadas
5. THE PWAs SHALL implementar una estrategia de limpieza de datos antiguos: eliminar hojas de ruta con más de 90 días desde su fecha de trabajo
6. THE PWAs SHALL preservar datos con estado PENDING_SYNC indefinidamente hasta que se sincronicen exitosamente

### Requirement 13: Manejo de Errores y Resiliencia

**User Story:** Como usuario del sistema, quiero que la aplicación maneje errores de forma clara y se recupere automáticamente cuando sea posible, para tener una experiencia confiable.

#### Acceptance Criteria

1. WHEN ocurre un error de red, THE PWA_Mobile SHALL mostrar un mensaje claro y continuar operando offline
2. WHEN el Backend está caído, THE PWA_Mobile SHALL detectar la situación y activar modo offline automáticamente
3. WHEN hay un error de validación, THE Sistema SHALL mostrar mensajes específicos indicando qué campo tiene el problema
4. WHEN ocurre un error inesperado, THE Sistema SHALL registrar el error con contexto suficiente para debugging
5. THE Backend SHALL implementar reintentos automáticos para operaciones transitorias fallidas

### Requirement 14: Seguridad y Autenticación

**User Story:** Como administrador del sistema, quiero que el acceso esté protegido con autenticación segura, para garantizar que solo usuarios autorizados accedan a la información.

#### Acceptance Criteria

1. THE Backend SHALL implementar autenticación basada en JWT con dos tipos de tokens:
   - Access Token: 15 minutos de expiración, usado para autenticar requests
   - Refresh Token: 90 días de expiración, usado para renovar Access Tokens
2. THE Backend SHALL hashear todas las contraseñas usando bcrypt con factor de trabajo mínimo de 12
3. THE Backend SHALL validar permisos basados en roles (técnico/administrador) para cada endpoint
4. THE Backend SHALL implementar rate limiting solo en endpoints de autenticación (máximo 5 intentos por minuto por IP)
5. THE Backend SHALL mantener una lista de Refresh Tokens revocados en base de datos para invalidación inmediata
6. THE PWAs SHALL nunca almacenar contraseñas en texto plano, solo tokens JWT
7. THE Backend SHALL incluir en el payload del JWT: userId, role, email, exp (expiration), iat (issued at)

### Requirement 15: Escalabilidad Futura

**User Story:** Como arquitecto del sistema, quiero que la arquitectura permita agregar nuevos módulos fácilmente, para escalar el sistema según las necesidades del negocio.

#### Acceptance Criteria

1. THE Backend SHALL seguir Clean Architecture con separación clara de capas (Domain, Application, Infrastructure, API)
2. THE Backend SHALL utilizar inyección de dependencias para facilitar testing y extensibilidad
3. THE PWA_Mobile SHALL estructurar componentes de forma modular para agregar nuevas funcionalidades
4. THE PWA_Desktop SHALL estructurar componentes de forma modular para agregar nuevos módulos administrativos
5. WHEN se agrega un nuevo módulo, THE Sistema SHALL requerir cambios mínimos en código existente

### Requirement 16: Gestión de Migraciones de Base de Datos

**User Story:** Como arquitecto del sistema, quiero un sistema de migraciones versionadas para la base de datos, para poder evolucionar el esquema de forma controlada y reproducible.

#### Acceptance Criteria

1. THE Backend SHALL mantener scripts de migración versionados dentro del repositorio backend
2. THE Sistema SHALL registrar las migraciones ejecutadas en una tabla de control (schema_migrations)
3. WHEN se despliega una nueva versión, THEN las migraciones pendientes SHALL ejecutarse automáticamente o mediante pipeline
4. THE Sistema SHALL permitir rollback controlado de cambios de esquema
5. THE migraciones SHALL ser idempotentes y auditables

### Requirement 17: Configuración Parametrizable de Bases de Datos del Sistema

**User Story:** Como instalador del sistema, quiero poder configurar los nombres y conexiones de las tres bases de datos del sistema (Master, Security, Negocio) durante la instalación, para evitar conflictos con otros softwares y permitir múltiples instalaciones independientes.

#### Acceptance Criteria

1. THE System SHALL utilizar tres bases de datos PostgreSQL separadas con responsabilidades específicas:
   - **Master**: Operaciones de sistema (backup, restore, gestión de instalaciones)
   - **Security**: Autenticación, usuarios, roles, tokens, permisos
   - **Negocio**: Entidades del dominio (hojas de ruta, clientes, equipos, órdenes futuras)
2. THE System SHALL permitir configurar externamente las connection strings de las tres bases mediante variables de entorno o archivo de configuración
3. THE System SHALL NO hardcodear nombres de bases de datos en el código fuente
4. WHEN se instala el sistema para una empresa, THE Installer SHALL generar automáticamente un identificador técnico (slug) a partir del nombre de la empresa
5. WHEN se genera el identificador técnico, THE Installer SHALL crear los nombres de bases siguiendo la convención: {product}_{context}_{nombreempresa} (ej: repapp_master_acme, repapp_security_acme, repapp_negocio_acme)
6. WHEN se crean las bases de datos, THE System SHALL aplicar automáticamente los esquemas y migraciones iniciales correspondientes a cada base
7. THE System SHALL validar que los nombres generados contengan solo caracteres válidos para PostgreSQL (a-z, 0-9, guión bajo)
8. THE System SHALL permitir modificar las connection strings sin requerir recompilación del sistema
9. WHEN existen múltiples instalaciones en el mismo servidor PostgreSQL, THE System SHALL permitir que todas coexistan sin conflictos de nombres de bases
10. THE Backend SHALL conectarse a las tres bases de datos simultáneamente mediante contextos de Entity Framework Core separados

### Requirement 18: Despliegue On-Premise del Backend (MVP)

**User Story:** Como arquitecto del sistema, quiero que el Backend pueda desplegarse en entornos on-premise dentro de redes locales del cliente, para permitir la operación del sistema sin dependencia de servicios cloud externos para funcionalidad básica.

#### Acceptance Criteria

1. THE Backend SHALL poder ejecutarse en infraestructura local del cliente (PC o servidor Windows/Linux)
2. THE Backend SHALL permitir su instalación mediante instalador automatizado o contenedor Docker
3. THE Backend SHALL exponer su API REST mediante HTTP/HTTPS en puerto configurable (default: 5000)
4. THE Backend SHALL permitir configuración mediante variables de entorno o archivo appsettings.json
5. THE Backend SHALL ser compatible con PostgreSQL instalado localmente o en la misma red LAN
6. WHEN el sistema se despliega en una red local, THE PWA_Desktop SHALL comunicarse con el Backend mediante localhost (127.0.0.1)
7. WHEN el sistema se despliega en una red local, THE PWA_Mobile SHALL poder comunicarse mediante IP LAN (ej: 192.168.1.100) o mediante API Gateway Cloud
8. THE Backend SHALL incluir el Agente de Conectividad como servicio opcional activable para acceso remoto

### Requirement 19: Gateway Cloud para Conectividad Remota Segura (MVP - Infraestructura)

**User Story:** Como arquitecto del sistema, quiero disponer de un API Gateway Cloud en el edge implementado sobre Cloudflare Workers que actúe como punto único de entrada y relay seguro entre los clientes móviles remotos y los Backends desplegados on-premise, para permitir el acceso remoto sin exponer la infraestructura local del cliente a internet.

#### Acceptance Criteria

1. THE Sistema SHALL incluir un API Gateway Cloud accesible públicamente desde internet (ej: api.repapp.com) que funcione como punto único de entrada para comunicaciones remotas
2. THE API Gateway Cloud SHALL estar implementado utilizando Cloudflare Workers como infraestructura edge serverless
3. THE Backend SHALL establecer una conexión saliente segura y persistente hacia el Gateway Cloud mediante el Agente de Conectividad
4. THE Gateway Cloud SHALL enrutar solicitudes provenientes de clientes móviles hacia el Backend correspondiente utilizando el canal de conexión previamente establecido
5. THE Gateway Cloud SHALL actuar exclusivamente como relay de infraestructura, sin almacenar datos de negocio ni contener lógica funcional del dominio
6. WHEN la conexión entre Backend y Gateway se interrumpe, THE Agente de Conectividad SHALL intentar reconectar automáticamente con backoff exponencial (5s, 10s, 20s, 40s, max 5min)
7. THE Gateway Cloud SHALL soportar enrutamiento multi-tenant mediante identificador único por instalación (tenant_id)
8. THE comunicación entre Clientes, Gateway y Backend SHALL realizarse mediante HTTPS/WSS (WebSocket Secure)
9. WHEN un cliente móvil accede desde fuera de la red local, THE PWA_Mobile SHALL comunicarse con el Backend únicamente a través del Gateway Cloud
10. WHEN un cliente móvil accede desde dentro de la red local, THE PWA_Mobile SHALL poder comunicarse directamente con el Backend mediante IP LAN (opcional, configurable)
11. THE disponibilidad del Gateway Cloud SHALL no afectar la operación local del sistema dentro de la red LAN del cliente
12. THE Gateway Cloud SHALL validar Access Tokens JWT antes de enrutar requests al Backend
13. THE implementación del Gateway Cloud SHALL ser gestionada como código en repositorio separado (repapp-gateway-cloud)

### Requirement 20: Conectividad Remota mediante Reverse Tunnel Seguro (MVP - Infraestructura)

**User Story:** Como arquitecto del sistema, quiero que cada Backend on-premise establezca un canal saliente seguro y persistente hacia la infraestructura cloud del sistema mediante WebSocket, para permitir conectividad remota sin exponer servicios locales, sin requerir configuración de red por parte del cliente y garantizando operación segura en entornos con NAT y firewalls restrictivos.

#### Acceptance Criteria

1. THE Agente de Conectividad SHALL establecer una conexión WebSocket Secure (WSS) saliente hacia el Gateway Cloud
2. THE Sistema SHALL permitir la comunicación bidireccional entre el Gateway Cloud y el Backend a través del WebSocket establecido, sin requerir apertura de puertos entrantes
3. THE conexión SHALL operar correctamente en entornos con NAT, firewalls restrictivos, direcciones IP dinámicas y proxies corporativos
4. THE Agente SHALL autenticarse al establecer el canal mediante credenciales únicas por instalación (tenant_id + tenant_secret)
5. THE Sistema SHALL permitir mantener múltiples canales activos simultáneamente correspondientes a diferentes clientes (multi-tenant)
6. WHEN el canal se interrumpe, THE Agente SHALL intentar reconectarse automáticamente con backoff exponencial (5s, 10s, 20s, 40s, max 5min)
7. THE canal de comunicación SHALL permanecer cifrado mediante TLS durante toda la sesión
8. THE Gateway Cloud SHALL identificar cada Backend conectado mediante tenant_id incluido en el handshake inicial
9. THE establecimiento del canal SHALL realizarse sin requerir intervención manual del cliente final
10. THE disponibilidad del canal remoto SHALL no afectar la operación local del sistema dentro de la red LAN
11. THE Agente SHALL enviar mensajes keep-alive cada 30 segundos para mantener la conexión activa
12. THE Gateway Cloud SHALL cerrar conexiones inactivas después de 90 segundos sin keep-alive

### Requirement 21: Agente de Conectividad On-Premise para Reverse Tunnel (MVP - Infraestructura)

**User Story:** Como arquitecto del sistema, quiero disponer de un agente de conectividad ejecutándose en el entorno on-premise del cliente que establezca y mantenga automáticamente el canal de comunicación saliente hacia la infraestructura cloud, para garantizar conectividad remota segura, resiliente y transparente sin exponer servicios locales ni requerir configuraciones de red complejas.

#### Acceptance Criteria

1. THE Sistema SHALL incluir un Agente de Conectividad instalable como servicio de Windows o daemon de Linux
2. THE Agente SHALL establecer automáticamente una conexión WSS hacia el Gateway Cloud al iniciar (ej: wss://gateway.repapp.com/connect)
3. THE Agente SHALL autenticarse utilizando credenciales únicas por instalación (tenant_id + tenant_secret) almacenadas en archivo de configuración local
4. THE Agente SHALL mantener la conexión persistente mediante keep-alive cada 30 segundos
5. WHEN la conexión se interrumpe, THE Agente SHALL intentar reconectarse automáticamente con backoff exponencial (5s, 10s, 20s, 40s, max 5min)
6. THE Agente SHALL actuar como proxy local, reenviando requests del Gateway Cloud al Backend local mediante HTTP (ej: http://localhost:5000)
7. THE Agente SHALL operar sin requerir apertura de puertos entrantes ni configuraciones manuales de firewall
8. THE Agente SHALL permitir configuración mediante archivo JSON (tenant_id, tenant_secret, gateway_url, backend_url)
9. THE Agente SHALL registrar logs de conexión, desconexión, errores y requests procesados
10. THE Agente SHALL ejecutarse como servicio independiente del Backend (puede iniciarse/detenerse por separado)
11. THE Agente SHALL incluirse en el instalador del Backend como componente opcional activable
12. THE Agente SHALL exponer endpoint de health check local (ej: http://localhost:9000/health) para monitoreo
13. WHEN el Backend local no responde, THE Agente SHALL retornar error 503 (Service Unavailable) al Gateway Cloud

### Requirement 22: Modelo de Datos del Dominio (MVP)

**User Story:** Como arquitecto del sistema, quiero definir el modelo de datos completo del dominio para el MVP, para establecer las entidades, atributos, relaciones y constraints que guiarán la implementación.

#### Acceptance Criteria

1. THE Sistema SHALL implementar las siguientes entidades principales:
   
   **Base de Datos Security**:
   - Rol (id: UUID, nombre: string unique, descripcion: string, activo: boolean, created_at: timestamp)
   - Usuario (id: UUID, email: string unique, password_hash: string, nombre: string, apellido: string, rol_id: UUID, activo: boolean, created_at: timestamp, updated_at: timestamp)
   - RefreshToken (id: UUID, usuario_id: UUID, token_hash: string unique, expires_at: timestamp, revoked: boolean, created_at: timestamp)
   
   **Base de Datos Negocio**:
   - HojaDeRuta (id: UUID, fecha: date, cliente_nombre: string, cliente_direccion: string, cliente_telefono: string, rango_horario: string, tipo_equipo: string, marca: string, modelo: string, en_garantia: boolean, defecto_manifestado: text, tecnico_id: UUID nullable, estado: enum[pendiente, asignada, descargada, completada], created_at: timestamp, updated_at: timestamp)
   
   **Base de Datos Master**:
   - Instalacion (id: UUID, nombre_empresa: string, slug: string unique, fecha_instalacion: timestamp, activa: boolean)
   - BackupLog (id: UUID, instalacion_id: UUID, tipo: enum[manual, automatico], fecha: timestamp, estado: enum[exitoso, fallido], ruta_archivo: string)
   
2. THE Sistema SHALL implementar las siguientes relaciones:
   - Usuario.rol_id → Rol.id (many-to-one, not null)
   - RefreshToken.usuario_id → Usuario.id (many-to-one, not null)
   - HojaDeRuta.tecnico_id → Usuario.id (many-to-one, nullable) - relación cross-database mediante UUID
   - BackupLog.instalacion_id → Instalacion.id (many-to-one, not null)
   
3. THE Sistema SHALL validar los siguientes constraints:
   - Usuario.email debe ser único y formato válido
   - Rol.nombre debe ser único
   - HojaDeRuta.fecha debe ser >= fecha actual al momento de creación
   - HojaDeRuta.tecnico_id debe referenciar un Usuario existente (validación en aplicación, no FK por cross-database)
   - Todos los UUIDs deben ser formato válido v4
   
4. THE Sistema SHALL implementar soft-delete para Usuario y Rol (campo activo=false) en lugar de eliminación física
5. THE Sistema SHALL incluir índices en: Usuario.email, Usuario.rol_id, Rol.nombre, HojaDeRuta.tecnico_id, HojaDeRuta.fecha, HojaDeRuta.estado, RefreshToken.token_hash, RefreshToken.usuario_id
6. THE Sistema SHALL crear roles predefinidos durante la instalación: "Técnico" y "Administrador"

### Requirement 23: Configuración de Endpoints y Detección de Red (MVP)

**User Story:** Como usuario del sistema, quiero que las PWAs detecten automáticamente si deben conectarse al Backend local o al Gateway Cloud, para simplificar la configuración y permitir operación tanto en red local como remota.

#### Acceptance Criteria

1. THE PWA_Desktop SHALL configurarse con endpoint fijo localhost (http://127.0.0.1:5000) ya que siempre corre en la misma PC que el Backend
2. THE PWA_Mobile SHALL permitir configuración manual de endpoint mediante pantalla de configuración
3. THE PWA_Mobile SHALL soportar dos modos de conexión:
   - Modo Local: conexión directa al Backend mediante IP LAN (ej: http://192.168.1.100:5000)
   - Modo Remoto: conexión al Backend mediante Gateway Cloud (ej: https://api.repapp.com)
4. THE PWA_Mobile SHALL almacenar la configuración de endpoint en IndexedDB
5. THE PWA_Mobile SHALL incluir botón "Probar Conexión" que valide conectividad con el endpoint configurado
6. WHEN la PWA_Mobile no puede conectarse al endpoint configurado, SHALL mostrar mensaje de error con sugerencias (verificar IP, verificar que Backend esté corriendo, verificar conexión a internet)
7. THE PWA_Mobile SHALL permitir cambiar entre modo Local y Remoto sin perder datos offline
8. THE Backend SHALL exponer endpoint GET /api/health que retorne status 200 y versión del sistema para validación de conectividad

### Requirement 24: Versionado y Compatibilidad de API (MVP)

**User Story:** Como arquitecto del sistema, quiero establecer una estrategia de versionado de API, para permitir evolución del sistema sin romper compatibilidad con clientes existentes.

#### Acceptance Criteria

1. THE Backend API SHALL incluir versionado en la URL base (ej: /api/v1/...)
2. THE Backend SHALL incluir header X-API-Version en todas las responses indicando la versión actual
3. THE PWAs SHALL incluir header X-Client-Version en todas las requests indicando su versión
4. THE Backend SHALL mantener compatibilidad hacia atrás dentro de la misma versión mayor (v1.x.x)
5. WHEN se introduce un breaking change, THE Backend SHALL incrementar la versión mayor (v1 → v2) y mantener ambas versiones activas durante período de transición (mínimo 90 días)
6. THE Backend SHALL retornar error 426 (Upgrade Required) cuando un cliente usa una versión obsoleta fuera del período de soporte
7. THE Sistema SHALL documentar cambios de API en archivo CHANGELOG.md en el repositorio backend