# Database Migrations

This directory contains SQL migration scripts for the RepApp system's three PostgreSQL databases.

## Directory Structure

```
Migrations/
├── Master/          # Master database migrations
├── Security/        # Security database migrations
├── Negocio/         # Negocio database migrations
└── README.md        # This file
```

## Migration Naming Convention

Migrations follow the format: `{version}_{description}.sql`

Example: `001_InitialCreate.sql`

## Automatic Migration Execution

The system includes a `MigrationRunner` service that can automatically execute pending migrations on application startup.

### Enable Automatic Migrations

In `Program.cs`, uncomment the following line:

```csharp
await app.Services.RunDatabaseMigrationsAsync();
```

### How It Works

1. The `MigrationRunner` checks the `schema_migrations` table in each database
2. For each migration file, it checks if the version has been applied
3. If not applied, it executes the SQL script within a transaction
4. On success, it records the migration in `schema_migrations`
5. On failure, it rolls back the transaction and throws an exception

## Manual Migration Execution

You can also execute migrations manually using `psql` or any PostgreSQL client:

### Master Database

```bash
psql -h localhost -U repapp_user -d repapp_master_yourcompany -f Migrations/Master/001_InitialCreate.sql
```

### Security Database

```bash
psql -h localhost -U repapp_user -d repapp_security_yourcompany -f Migrations/Security/001_InitialCreate.sql
```

### Negocio Database

```bash
psql -h localhost -U repapp_user -d repapp_negocio_yourcompany -f Migrations/Negocio/001_InitialCreate.sql
```

## Migration Features

### Idempotency

All migrations use `CREATE TABLE IF NOT EXISTS` and `ON CONFLICT DO NOTHING` to ensure they can be run multiple times safely.

### Transaction Safety

The `MigrationRunner` executes each migration within a transaction, ensuring atomicity. If any part of a migration fails, the entire migration is rolled back.

### Migration Tracking

Each database has a `schema_migrations` table that tracks:
- `version`: The migration version (e.g., "001_InitialCreate")
- `applied_at`: Timestamp when the migration was applied
- `description`: Human-readable description of the migration
- `database_name`: Which database the migration belongs to (master/security/negocio)

## Adding New Migrations

1. Create a new SQL file in the appropriate database folder
2. Use the next sequential version number (e.g., `002_AddNewTable.sql`)
3. Include the migration tracking SQL at the end:

```sql
INSERT INTO schema_migrations (version, description, database_name)
VALUES ('002_AddNewTable', 'Description of changes', 'master')
ON CONFLICT (version) DO NOTHING;
```

4. Add the migration to the corresponding method in `MigrationRunner.cs`:
   - `GetMasterMigrations()` for Master database
   - `GetSecurityMigrations()` for Security database
   - `GetNegocioMigrations()` for Negocio database

## Initial Migrations

### 001_InitialCreate (Master Database)

Creates:
- `schema_migrations` table for tracking migrations
- `instalaciones` table for installation records
- `backup_logs` table for backup history
- Indexes on `instalacion_id` and `fecha`

### 001_InitialCreate (Security Database)

Creates:
- `schema_migrations` table for tracking migrations
- `roles` table with predefined roles (Técnico, Administrador)
- `usuarios` table for user accounts
- `refresh_tokens` table for JWT refresh tokens
- Indexes on `email`, `rol_id`, `token_hash`, `usuario_id`

### 001_InitialCreate (Negocio Database)

Creates:
- `schema_migrations` table for tracking migrations
- `hojas_de_ruta` table for work orders
- Indexes on `tecnico_id`, `fecha`, `estado`

Note: `tecnico_id` in `hojas_de_ruta` has no FK constraint because it references `usuarios` in a different database. Validation is performed at the application layer.

## Rollback Strategy

Currently, rollback is not automated. To rollback a migration:

1. Manually write and execute a rollback SQL script
2. Remove the migration record from `schema_migrations`:

```sql
DELETE FROM schema_migrations WHERE version = '002_AddNewTable';
```

## Best Practices

1. **Test migrations** on a development database before applying to production
2. **Backup databases** before running migrations in production
3. **Keep migrations small** and focused on a single change
4. **Use transactions** for all schema changes
5. **Make migrations idempotent** using `IF NOT EXISTS` and `ON CONFLICT`
6. **Document breaking changes** in migration descriptions
7. **Never modify** existing migration files after they've been applied

## Troubleshooting

### Migration fails with "relation already exists"

This usually means the migration was partially applied. Check the `schema_migrations` table to see if it was recorded. If not, you may need to manually clean up and re-run.

### Connection timeout during migration

Increase the command timeout in `MigrationRunner.cs` (currently set to 300 seconds).

### Permission denied errors

Ensure the database user has sufficient privileges:

```sql
GRANT ALL PRIVILEGES ON DATABASE repapp_master_yourcompany TO repapp_user;
GRANT ALL PRIVILEGES ON ALL TABLES IN SCHEMA public TO repapp_user;
GRANT ALL PRIVILEGES ON ALL SEQUENCES IN SCHEMA public TO repapp_user;
```
