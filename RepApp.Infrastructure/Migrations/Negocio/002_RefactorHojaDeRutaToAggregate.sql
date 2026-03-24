-- Migration: 002_RefactorHojaDeRutaToAggregate
-- Database: Negocio
-- Description: Refactor HojaDeRuta to be an aggregate root with multiple services
-- Date: 2024-01-16

-- Create new table for hojas_de_ruta_servicios (child entities)
CREATE TABLE IF NOT EXISTS hojas_de_ruta_servicios (
    id UUID PRIMARY KEY,
    hoja_de_ruta_id UUID NOT NULL,
    orden INT NOT NULL,
    cliente_nombre VARCHAR(255) NOT NULL,
    cliente_direccion VARCHAR(500) NOT NULL,
    cliente_telefono VARCHAR(50),
    rango_horario VARCHAR(100),
    tipo_equipo VARCHAR(100) NOT NULL,
    marca VARCHAR(100),
    modelo VARCHAR(100),
    en_garantia BOOLEAN NOT NULL DEFAULT FALSE,
    defecto_manifestado TEXT,
    created_at TIMESTAMP NOT NULL DEFAULT NOW(),
    updated_at TIMESTAMP NOT NULL DEFAULT NOW(),
    FOREIGN KEY (hoja_de_ruta_id) REFERENCES hojas_de_ruta(id) ON DELETE CASCADE
);

-- Create indexes for hojas_de_ruta_servicios
CREATE INDEX IF NOT EXISTS idx_servicios_hoja_ruta ON hojas_de_ruta_servicios(hoja_de_ruta_id);
CREATE UNIQUE INDEX IF NOT EXISTS idx_servicios_hoja_orden ON hojas_de_ruta_servicios(hoja_de_ruta_id, orden);

-- Migrate existing data from hojas_de_ruta to hojas_de_ruta_servicios
-- Each existing hoja_de_ruta becomes a hoja with one service
INSERT INTO hojas_de_ruta_servicios (
    id,
    hoja_de_ruta_id,
    orden,
    cliente_nombre,
    cliente_direccion,
    cliente_telefono,
    rango_horario,
    tipo_equipo,
    marca,
    modelo,
    en_garantia,
    defecto_manifestado,
    created_at,
    updated_at
)
SELECT 
    gen_random_uuid() as id,  -- Generate new UUID for service
    id as hoja_de_ruta_id,
    1 as orden,  -- First service in the route
    cliente_nombre,
    cliente_direccion,
    cliente_telefono,
    rango_horario,
    tipo_equipo,
    marca,
    modelo,
    en_garantia,
    defecto_manifestado,
    created_at,
    updated_at
FROM hojas_de_ruta
WHERE cliente_nombre IS NOT NULL;  -- Only migrate rows with client data

-- Remove client-specific columns from hojas_de_ruta table
-- These columns are now in hojas_de_ruta_servicios
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS cliente_nombre;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS cliente_direccion;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS cliente_telefono;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS rango_horario;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS tipo_equipo;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS marca;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS modelo;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS en_garantia;
ALTER TABLE hojas_de_ruta DROP COLUMN IF EXISTS defecto_manifestado;

-- Record this migration
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('002_RefactorHojaDeRutaToAggregate', 'Refactor HojaDeRuta to aggregate root with multiple services', 'negocio')
ON CONFLICT (version) DO NOTHING;
