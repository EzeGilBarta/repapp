# PowerShell script to run database migrations manually
# Usage: .\RunMigrations.ps1 -Host localhost -User repapp_user -CompanySlug acme

param(
    [Parameter(Mandatory=$true)]
    [string]$DbHost,
    
    [Parameter(Mandatory=$true)]
    [string]$User,
    
    [Parameter(Mandatory=$true)]
    [string]$CompanySlug,
    
    [Parameter(Mandatory=$false)]
    [int]$Port = 5432
)

$ErrorActionPreference = "Stop"

Write-Host "RepApp Database Migration Runner" -ForegroundColor Cyan
Write-Host "=================================" -ForegroundColor Cyan
Write-Host ""

# Database names
$masterDb = "repapp_master_$CompanySlug"
$securityDb = "repapp_security_$CompanySlug"
$negocioDb = "repapp_negocio_$CompanySlug"

# Function to run a migration
function Run-Migration {
    param(
        [string]$Database,
        [string]$MigrationFile
    )
    
    Write-Host "Running migration on $Database..." -ForegroundColor Yellow
    Write-Host "  File: $MigrationFile" -ForegroundColor Gray
    
    $env:PGPASSWORD = Read-Host "Enter password for user $User"
    
    try {
        & "C:\Program Files\PostgreSQL\18\bin\psql.exe" -h $DbHost -p $Port -U $User -d $Database -f $MigrationFile
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "  Migration completed successfully" -ForegroundColor Green
        } else {
            Write-Host "  Migration failed with exit code $LASTEXITCODE" -ForegroundColor Red
            exit 1
        }
    }
    catch {
        Write-Host "  Error: $_" -ForegroundColor Red
        exit 1
    }
    
    Write-Host ""
}

# Run Master database migrations
Write-Host "Master Database Migrations" -ForegroundColor Cyan
Write-Host "--------------------------" -ForegroundColor Cyan
Run-Migration -Database $masterDb -MigrationFile "Master/001_InitialCreate.sql"

# Run Security database migrations
Write-Host "Security Database Migrations" -ForegroundColor Cyan
Write-Host "----------------------------" -ForegroundColor Cyan
Run-Migration -Database $securityDb -MigrationFile "Security/001_InitialCreate.sql"

# Run Negocio database migrations
Write-Host "Negocio Database Migrations" -ForegroundColor Cyan
Write-Host "---------------------------" -ForegroundColor Cyan
Run-Migration -Database $negocioDb -MigrationFile "Negocio/001_InitialCreate.sql"
Run-Migration -Database $negocioDb -MigrationFile "Negocio/002_RefactorHojaDeRutaToAggregate.sql"

Write-Host "All migrations completed successfully!" -ForegroundColor Green
