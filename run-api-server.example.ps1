# run-api-server.example.ps1
# Copiar este archivo como run-api-server.ps1 y completar con los valores reales.
# run-api-server.ps1 esta en .gitignore y NO debe commitearse.

Write-Host "Setting environment variables..." -ForegroundColor Cyan

# JWT Configuration
$env:JWT_SECRET_KEY = "your-secret-key-minimum-32-characters-long"
$env:JWT_ISSUER = "RepApp"
$env:JWT_AUDIENCE = "RepApp"

# Master Database
$env:REPAPP_MASTER_DB_HOST = "localhost"
$env:REPAPP_MASTER_DB_PORT = "5432"
$env:REPAPP_MASTER_DB_NAME = "repapp_master_yourcompany"
$env:REPAPP_MASTER_DB_USER = "postgres"
$env:REPAPP_MASTER_DB_PASSWORD = "your_db_password"

# Security Database
$env:REPAPP_SECURITY_DB_HOST = "localhost"
$env:REPAPP_SECURITY_DB_PORT = "5432"
$env:REPAPP_SECURITY_DB_NAME = "repapp_security_yourcompany"
$env:REPAPP_SECURITY_DB_USER = "postgres"
$env:REPAPP_SECURITY_DB_PASSWORD = "your_db_password"

# Negocio Database
$env:REPAPP_NEGOCIO_DB_HOST = "localhost"
$env:REPAPP_NEGOCIO_DB_PORT = "5432"
$env:REPAPP_NEGOCIO_DB_NAME = "repapp_negocio_yourcompany"
$env:REPAPP_NEGOCIO_DB_USER = "postgres"
$env:REPAPP_NEGOCIO_DB_PASSWORD = "your_db_password"

Write-Host "Environment variables set!" -ForegroundColor Green
Write-Host ""
Write-Host "Starting API server..." -ForegroundColor Cyan
Write-Host ""

cd RepApp.API
dotnet run
