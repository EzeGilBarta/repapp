-- Migration: 001_InitialCreate
-- Database: Negocio
-- Description: Initial schema creation for Negocio database
-- Date: 2024-01-15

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
    tecnico_id UUID,  -- Cross-database reference (no FK constraint)
    estado VARCHAR(20) NOT NULL CHECK (estado IN ('pendiente', 'asignada', 'descargada', 'completada')),
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW()
);

-- Create indexes for hojas_de_ruta
-- Note: tecnico_id has no FK constraint because it references usuarios in another database
-- Validation is performed at the application layer
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_tecnico ON hojas_de_ruta(tecnico_id);
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_fecha ON hojas_de_ruta(fecha);
CREATE INDEX IF NOT EXISTS idx_hojas_ruta_estado ON hojas_de_ruta(estado);

-- Record this migration
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('001_InitialCreate', 'Initial schema creation for Negocio database', 'negocio')
ON CONFLICT (version) DO NOTHING;
