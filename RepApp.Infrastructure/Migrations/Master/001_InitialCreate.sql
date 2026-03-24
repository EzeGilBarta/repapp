-- Migration: 001_InitialCreate
-- Database: Master
-- Description: Initial schema creation for Master database
-- Date: 2024-01-15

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
