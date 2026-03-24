#!/bin/bash
# Bash script to run database migrations manually
# Usage: ./run-migrations.sh <host> <user> <company_slug> [port]

set -e

if [ $# -lt 3 ]; then
    echo "Usage: $0 <host> <user> <company_slug> [port]"
    echo "Example: $0 localhost repapp_user acme 5432"
    exit 1
fi

HOST=$1
USER=$2
COMPANY_SLUG=$3
PORT=${4:-5432}

echo "RepApp Database Migration Runner"
echo "================================="
echo ""

# Database names
MASTER_DB="repapp_master_${COMPANY_SLUG}"
SECURITY_DB="repapp_security_${COMPANY_SLUG}"
NEGOCIO_DB="repapp_negocio_${COMPANY_SLUG}"

# Function to run a migration
run_migration() {
    local database=$1
    local migration_file=$2
    
    echo "Running migration on ${database}..."
    echo "  File: ${migration_file}"
    
    if psql -h "$HOST" -p "$PORT" -U "$USER" -d "$database" -f "$migration_file"; then
        echo "  ✓ Migration completed successfully"
    else
        echo "  ✗ Migration failed"
        exit 1
    fi
    
    echo ""
}

# Run Master database migrations
echo "Master Database Migrations"
echo "--------------------------"
run_migration "$MASTER_DB" "Master/001_InitialCreate.sql"

# Run Security database migrations
echo "Security Database Migrations"
echo "----------------------------"
run_migration "$SECURITY_DB" "Security/001_InitialCreate.sql"

# Run Negocio database migrations
echo "Negocio Database Migrations"
echo "---------------------------"
run_migration "$NEGOCIO_DB" "Negocio/001_InitialCreate.sql"

echo "All migrations completed successfully!"
