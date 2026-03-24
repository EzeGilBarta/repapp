using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using RepApp.Infrastructure.Data;

namespace RepApp.Infrastructure.Services;

/// <summary>
/// Service responsible for executing database migrations
/// </summary>
public class MigrationRunner
{
    private readonly ILogger<MigrationRunner> _logger;
    private readonly MasterDbContext _masterContext;
    private readonly SecurityDbContext _securityContext;
    private readonly NegocioDbContext _negocioContext;

    public MigrationRunner(
        ILogger<MigrationRunner> logger,
        MasterDbContext masterContext,
        SecurityDbContext securityContext,
        NegocioDbContext negocioContext)
    {
        _logger = logger;
        _masterContext = masterContext;
        _securityContext = securityContext;
        _negocioContext = negocioContext;
    }

    /// <summary>
    /// Executes all pending migrations for all databases
    /// </summary>
    public async Task ExecuteAllMigrationsAsync()
    {
        _logger.LogInformation("Starting migration execution for all databases");

        try
        {
            await ExecuteMasterMigrationsAsync();
            await ExecuteSecurityMigrationsAsync();
            await ExecuteNegocioMigrationsAsync();

            _logger.LogInformation("All migrations completed successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing migrations");
            throw;
        }
    }

    /// <summary>
    /// Executes pending migrations for Master database
    /// </summary>
    private async Task ExecuteMasterMigrationsAsync()
    {
        _logger.LogInformation("Executing Master database migrations");
        
        var connectionString = _masterContext.Database.GetConnectionString();
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Master database connection string is not configured");
        }

        var migrations = GetMasterMigrations();
        await ExecuteMigrationsForDatabaseAsync(connectionString, migrations, "master");
    }

    /// <summary>
    /// Executes pending migrations for Security database
    /// </summary>
    private async Task ExecuteSecurityMigrationsAsync()
    {
        _logger.LogInformation("Executing Security database migrations");
        
        var connectionString = _securityContext.Database.GetConnectionString();
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Security database connection string is not configured");
        }

        var migrations = GetSecurityMigrations();
        await ExecuteMigrationsForDatabaseAsync(connectionString, migrations, "security");
    }

    /// <summary>
    /// Executes pending migrations for Negocio database
    /// </summary>
    private async Task ExecuteNegocioMigrationsAsync()
    {
        _logger.LogInformation("Executing Negocio database migrations");
        
        var connectionString = _negocioContext.Database.GetConnectionString();
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("Negocio database connection string is not configured");
        }

        var migrations = GetNegocioMigrations();
        await ExecuteMigrationsForDatabaseAsync(connectionString, migrations, "negocio");
    }

    /// <summary>
    /// Executes migrations for a specific database
    /// </summary>
    private async Task ExecuteMigrationsForDatabaseAsync(
        string connectionString, 
        List<Migration> migrations, 
        string databaseName)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();

        foreach (var migration in migrations)
        {
            if (await IsMigrationAppliedAsync(connection, migration.Version))
            {
                _logger.LogInformation(
                    "Migration {Version} already applied to {Database}, skipping", 
                    migration.Version, 
                    databaseName);
                continue;
            }

            _logger.LogInformation(
                "Applying migration {Version} to {Database}: {Description}", 
                migration.Version, 
                databaseName, 
                migration.Description);

            await using var transaction = await connection.BeginTransactionAsync();
            
            try
            {
                // Execute the migration SQL
                await using var command = new NpgsqlCommand(migration.Sql, connection, transaction);
                command.CommandTimeout = 300; // 5 minutes timeout
                await command.ExecuteNonQueryAsync();

                await transaction.CommitAsync();
                
                _logger.LogInformation(
                    "Successfully applied migration {Version} to {Database}", 
                    migration.Version, 
                    databaseName);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                _logger.LogError(
                    ex, 
                    "Failed to apply migration {Version} to {Database}", 
                    migration.Version, 
                    databaseName);
                throw;
            }
        }
    }

    /// <summary>
    /// Checks if a migration has already been applied
    /// </summary>
    private async Task<bool> IsMigrationAppliedAsync(NpgsqlConnection connection, string version)
    {
        try
        {
            const string checkSql = @"
                SELECT EXISTS (
                    SELECT 1 FROM schema_migrations WHERE version = @version
                )";

            await using var command = new NpgsqlCommand(checkSql, connection);
            command.Parameters.AddWithValue("version", version);

            var result = await command.ExecuteScalarAsync();
            return result != null && (bool)result;
        }
        catch (PostgresException ex) when (ex.SqlState == "42P01") // Table does not exist
        {
            // schema_migrations table doesn't exist yet, so no migrations have been applied
            return false;
        }
    }

    /// <summary>
    /// Gets the list of Master database migrations
    /// </summary>
    private List<Migration> GetMasterMigrations()
    {
        return new List<Migration>
        {
            new Migration
            {
                Version = "001_InitialCreate",
                Description = "Initial schema creation for Master database",
                Sql = GetMasterInitialCreateSql()
            }
        };
    }

    /// <summary>
    /// Gets the list of Security database migrations
    /// </summary>
    private List<Migration> GetSecurityMigrations()
    {
        return new List<Migration>
        {
            new Migration
            {
                Version = "001_InitialCreate",
                Description = "Initial schema creation for Security database with predefined roles",
                Sql = GetSecurityInitialCreateSql()
            }
        };
    }

    /// <summary>
    /// Gets the list of Negocio database migrations
    /// </summary>
    private List<Migration> GetNegocioMigrations()
    {
        return new List<Migration>
        {
            new Migration
            {
                Version = "001_InitialCreate",
                Description = "Initial schema creation for Negocio database",
                Sql = GetNegocioInitialCreateSql()
            }
        };
    }

    private string GetMasterInitialCreateSql()
    {
        return @"
-- Create schema_migrations table first (used to track applied migrations)
CREATE TABLE IF NOT EXISTS schema_migrations (
    version VARCHAR(50) PRIMARY KEY,
    applied_at TIMESTAMP NOT NULL DEFAULT NOW(),
    description TEXT,
    database_name VARCHAR(50) NOT NULL
);

-- Create instalaciones table
CREATE TABLE IF NOT EXISTS instalaciones (
    id UUID PRIMARY KEY,
    nombre_empresa VARCHAR(255) NOT NULL,
    slug VARCHAR(100) NOT NULL UNIQUE,
    fecha_instalacion TIMESTAMP NOT NULL DEFAULT NOW(),
    activa BOOLEAN NOT NULL DEFAULT TRUE
);

-- Create backup_logs table
CREATE TABLE IF NOT EXISTS backup_logs (
    id UUID PRIMARY KEY,
    instalacion_id UUID NOT NULL,
    tipo VARCHAR(20) NOT NULL CHECK (tipo IN ('manual', 'automatico')),
    fecha TIMESTAMP NOT NULL DEFAULT NOW(),
    estado VARCHAR(20) NOT NULL CHECK (estado IN ('exitoso', 'fallido')),
    ruta_archivo VARCHAR(500),
    mensaje_error TEXT,
    FOREIGN KEY (instalacion_id) REFERENCES instalaciones(id) ON DELETE RESTRICT
);

-- Create indexes for backup_logs
CREATE INDEX IF NOT EXISTS idx_backup_logs_instalacion ON backup_logs(instalacion_id);
CREATE INDEX IF NOT EXISTS idx_backup_logs_fecha ON backup_logs(fecha);

-- Record this migration
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('001_InitialCreate', 'Initial schema creation for Master database', 'master')
ON CONFLICT (version) DO NOTHING;
";
    }

    private string GetSecurityInitialCreateSql()
    {
        return @"
-- Create schema_migrations table first (used to track applied migrations)
CREATE TABLE IF NOT EXISTS schema_migrations (
    version VARCHAR(50) PRIMARY KEY,
    applied_at TIMESTAMP NOT NULL DEFAULT NOW(),
    description TEXT,
    database_name VARCHAR(50) NOT NULL
);

-- Create roles table
CREATE TABLE IF NOT EXISTS roles (
    id UUID PRIMARY KEY,
    nombre VARCHAR(50) NOT NULL UNIQUE,
    descripcion VARCHAR(255),
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Create indexes for roles
CREATE INDEX IF NOT EXISTS idx_roles_nombre ON roles(nombre);
CREATE INDEX IF NOT EXISTS idx_roles_activo ON roles(activo);

-- Create usuarios table
CREATE TABLE IF NOT EXISTS usuarios (
    id UUID PRIMARY KEY,
    email VARCHAR(255) NOT NULL UNIQUE,
    password_hash VARCHAR(255) NOT NULL,
    nombre VARCHAR(100) NOT NULL,
    apellido VARCHAR(100) NOT NULL,
    rol_id UUID NOT NULL,
    activo BOOLEAN NOT NULL DEFAULT TRUE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (rol_id) REFERENCES roles(id) ON DELETE RESTRICT
);

-- Create indexes for usuarios
CREATE INDEX IF NOT EXISTS idx_usuarios_email ON usuarios(email);
CREATE INDEX IF NOT EXISTS idx_usuarios_rol ON usuarios(rol_id);
CREATE INDEX IF NOT EXISTS idx_usuarios_activo ON usuarios(activo);

-- Create refresh_tokens table
CREATE TABLE IF NOT EXISTS refresh_tokens (
    id UUID PRIMARY KEY,
    usuario_id UUID NOT NULL,
    token_hash VARCHAR(255) NOT NULL UNIQUE,
    expires_at TIMESTAMP NOT NULL,
    revoked BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (usuario_id) REFERENCES usuarios(id) ON DELETE RESTRICT
);

-- Create indexes for refresh_tokens
CREATE INDEX IF NOT EXISTS idx_refresh_tokens_usuario ON refresh_tokens(usuario_id);
CREATE INDEX IF NOT EXISTS idx_refresh_tokens_hash ON refresh_tokens(token_hash);
CREATE INDEX IF NOT EXISTS idx_refresh_tokens_expires ON refresh_tokens(expires_at);

-- Insert predefined roles: 'Técnico' and 'Administrador'
INSERT INTO roles (id, nombre, descripcion, activo, created_at)
VALUES 
    (gen_random_uuid(), 'Tecnico', 'Usuario técnico de campo con acceso a hojas de ruta asignadas', TRUE, NOW()),
    (gen_random_uuid(), 'Administrador', 'Usuario administrativo con acceso completo al sistema', TRUE, NOW())
ON CONFLICT (nombre) DO NOTHING;

-- Record this migration
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('001_InitialCreate', 'Initial schema creation for Security database with predefined roles', 'security')
ON CONFLICT (version) DO NOTHING;
";
    }

    private string GetNegocioInitialCreateSql()
    {
        return @"
-- Create schema_migrations table first (used to track applied migrations)
CREATE TABLE IF NOT EXISTS schema_migrations (
    version VARCHAR(50) PRIMARY KEY,
    applied_at TIMESTAMP NOT NULL DEFAULT NOW(),
    description TEXT,
    database_name VARCHAR(50) NOT NULL
);

-- Create hojas_de_ruta table
CREATE TABLE IF NOT EXISTS hojas_de_ruta (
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
    tecnico_id UUID,
    estado VARCHAR(20) NOT NULL CHECK (estado IN ('pendiente', 'asignada', 'descargada', 'completada')),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Create indexes for hojas_de_ruta
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_tecnico ON hojas_de_ruta(tecnico_id);
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_fecha ON hojas_de_ruta(fecha);
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_estado ON hojas_de_ruta(estado);

-- Record this migration
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('001_InitialCreate', 'Initial schema creation for Negocio database', 'negocio')
ON CONFLICT (version) DO NOTHING;
";
    }

    /// <summary>
    /// Represents a database migration
    /// </summary>
    private class Migration
    {
        public string Version { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Sql { get; set; } = string.Empty;
    }
}
