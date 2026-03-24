# test-backend-api-complete.example.ps1
# Copiar este archivo como test-backend-api-complete.ps1 y ajustar los valores.
# test-backend-api-complete.ps1 esta en .gitignore y NO debe commitearse.
#
# Prerequisitos:
#   - El servidor debe estar corriendo (.\run-api-server.ps1)
#   - Debe existir un usuario admin con email/password configurados abajo
#
# Uso:
#   powershell -ExecutionPolicy Bypass -File test-backend-api-complete.ps1

$baseUrl = "http://localhost:5282"
$apiVersion = "1.0.0"

# Credenciales del usuario administrador de prueba
$adminEmail = "admin@repapp.com"
$adminPassword = "Admin123!"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Backend API Complete Testing Script" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

function Invoke-ApiRequest {
    param(
        [string]$Method,
        [string]$Endpoint,
        [object]$Body = $null,
        [string]$AccessToken = $null
    )
    
    $headers = @{
        "Content-Type" = "application/json"
        "X-Client-Version" = $apiVersion
    }
    
    if ($AccessToken) {
        $headers["Authorization"] = "Bearer $AccessToken"
    }
    
    $uri = "$baseUrl$Endpoint"
    
    try {
        if ($Body) {
            $jsonBody = $Body | ConvertTo-Json -Depth 10
            $response = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -Body $jsonBody -UseBasicParsing
        } else {
            $response = Invoke-WebRequest -Uri $uri -Method $Method -Headers $headers -UseBasicParsing
        }
        
        return @{
            Success = $true
            StatusCode = $response.StatusCode
            Content = $response.Content | ConvertFrom-Json
            Headers = $response.Headers
        }
    } catch {
        return @{
            Success = $false
            StatusCode = $_.Exception.Response.StatusCode.value__
            Error = $_.Exception.Message
        }
    }
}

# Test 1: Health Check
Write-Host "Test 1: Health Check Endpoint" -ForegroundColor Yellow
$result = Invoke-ApiRequest -Method "GET" -Endpoint "/api/health"
if ($result.Success -and $result.StatusCode -eq 200) {
    Write-Host "[PASS] Health check passed" -ForegroundColor Green
    Write-Host "  Status: $($result.Content.status)" -ForegroundColor Gray
    Write-Host "  Version: $($result.Content.version)" -ForegroundColor Gray
} else {
    Write-Host "[FAIL] Health check failed: $($result.Error)" -ForegroundColor Red
    exit 1
}
Write-Host ""

# Test 2: Login
Write-Host "Test 2: Authentication - Login" -ForegroundColor Yellow
$loginRequest = @{ email = $adminEmail; password = $adminPassword }
$loginResult = Invoke-ApiRequest -Method "POST" -Endpoint "/api/v1/auth/login" -Body $loginRequest
if ($loginResult.Success -and $loginResult.StatusCode -eq 200) {
    Write-Host "[PASS] Login successful" -ForegroundColor Green
    $accessToken = $loginResult.Content.accessToken
    $refreshToken = $loginResult.Content.refreshToken
    Write-Host "  User: $($loginResult.Content.user.nombre) $($loginResult.Content.user.apellido)" -ForegroundColor Gray
    Write-Host "  Role: $($loginResult.Content.user.rol)" -ForegroundColor Gray
} else {
    Write-Host "[FAIL] Login failed: $($loginResult.Error)" -ForegroundColor Red
    exit 1
}
Write-Host ""

# Test 3: Token Refresh
Write-Host "Test 3: Authentication - Token Refresh" -ForegroundColor Yellow
Start-Sleep -Seconds 2
$refreshResult = Invoke-ApiRequest -Method "POST" -Endpoint "/api/v1/auth/refresh" -Body @{ refreshToken = $refreshToken }
if ($refreshResult.Success -and $refreshResult.StatusCode -eq 200) {
    Write-Host "[PASS] Token refresh successful" -ForegroundColor Green
    $accessToken = $refreshResult.Content.accessToken
    $refreshToken = $refreshResult.Content.refreshToken
} else {
    Write-Host "[FAIL] Token refresh failed: $($refreshResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 4: Get All Roles
Write-Host "Test 4: Get All Roles" -ForegroundColor Yellow
$rolesResult = Invoke-ApiRequest -Method "GET" -Endpoint "/api/v1/roles" -AccessToken $accessToken
if ($rolesResult.Success -and $rolesResult.StatusCode -eq 200) {
    Write-Host "[PASS] Get roles successful - Found $($rolesResult.Content.Count) roles" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Get roles failed: $($rolesResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 5: Get All Usuarios
Write-Host "Test 5: Get All Usuarios" -ForegroundColor Yellow
$usuariosResult = Invoke-ApiRequest -Method "GET" -Endpoint "/api/v1/usuarios" -AccessToken $accessToken
if ($usuariosResult.Success -and $usuariosResult.StatusCode -eq 200) {
    Write-Host "[PASS] Get usuarios successful - Found $($usuariosResult.Content.Count) usuarios" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Get usuarios failed: $($usuariosResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 6: Get Tecnicos
Write-Host "Test 6: Get Usuarios by Role (Tecnico)" -ForegroundColor Yellow
$tecnicosResult = Invoke-ApiRequest -Method "GET" -Endpoint "/api/v1/usuarios?rolNombre=Tecnico" -AccessToken $accessToken
if ($tecnicosResult.Success -and $tecnicosResult.StatusCode -eq 200) {
    Write-Host "[PASS] Get tecnicos successful - Found $($tecnicosResult.Content.Count) tecnicos" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Get tecnicos failed: $($tecnicosResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 7: Create Hoja de Ruta
Write-Host "Test 7: Create Hoja de Ruta" -ForegroundColor Yellow
$hojaId = [Guid]::NewGuid().ToString()
$servicioId = [Guid]::NewGuid().ToString()
$createHojaRequest = @{
    id = $hojaId
    fecha = (Get-Date).AddDays(1).ToString("yyyy-MM-dd")
    servicios = @(
        @{
            id = $servicioId
            clienteNombre = "Test Cliente"
            clienteDireccion = "Test Direccion 123"
            clienteTelefono = "123456789"
            rangoHorario = "09:00 - 12:00"
            tipoEquipo = "Refrigerador"
            marca = "Samsung"
            modelo = "RF28R7351SR"
            enGarantia = $true
            defectoManifestado = "No enfria correctamente"
        }
    )
}
$createHojaResult = Invoke-ApiRequest -Method "POST" -Endpoint "/api/v1/hojas-ruta" -Body $createHojaRequest -AccessToken $accessToken
if ($createHojaResult.Success -and $createHojaResult.StatusCode -eq 201) {
    Write-Host "[PASS] Create hoja de ruta successful" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Create hoja de ruta failed: $($createHojaResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 8: Get All Hojas de Ruta
Write-Host "Test 8: Get All Hojas de Ruta" -ForegroundColor Yellow
$hojasResult = Invoke-ApiRequest -Method "GET" -Endpoint "/api/v1/hojas-ruta" -AccessToken $accessToken
if ($hojasResult.Success -and $hojasResult.StatusCode -eq 200) {
    Write-Host "[PASS] Get hojas de ruta successful - Found $($hojasResult.Content.Count) hojas" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Get hojas de ruta failed: $($hojasResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 9: Assign Tecnico
Write-Host "Test 9: Assign Tecnico to Hoja de Ruta" -ForegroundColor Yellow
if ($tecnicosResult.Success -and $tecnicosResult.Content.Count -gt 0) {
    $tecnicoId = $tecnicosResult.Content[0].id
    $assignResult = Invoke-ApiRequest -Method "PUT" -Endpoint "/api/v1/hojas-ruta/$hojaId/asignar" -Body @{ tecnicoId = $tecnicoId } -AccessToken $accessToken
    if ($assignResult.Success -and $assignResult.StatusCode -eq 200) {
        Write-Host "[PASS] Assign tecnico successful" -ForegroundColor Green
    } else {
        Write-Host "[FAIL] Assign tecnico failed: $($assignResult.Error)" -ForegroundColor Red
    }
} else {
    Write-Host "[SKIP] Skipped - No tecnicos available" -ForegroundColor Yellow
}
Write-Host ""

# Test 10: Modify Hoja de Ruta
Write-Host "Test 10: Modify Hoja de Ruta" -ForegroundColor Yellow
$modifyHojaRequest = @{
    fecha = (Get-Date).AddDays(2).ToString("yyyy-MM-dd")
    serviciosAModificar = @(@{ id = $servicioId; clienteTelefono = "987654321" })
}
$modifyHojaResult = Invoke-ApiRequest -Method "PUT" -Endpoint "/api/v1/hojas-ruta/$hojaId" -Body $modifyHojaRequest -AccessToken $accessToken
if ($modifyHojaResult.Success -and $modifyHojaResult.StatusCode -eq 200) {
    Write-Host "[PASS] Modify hoja de ruta successful" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Modify hoja de ruta failed: $($modifyHojaResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 11: Create Usuario
Write-Host "Test 11: Create Usuario" -ForegroundColor Yellow
$usuarioId = [Guid]::NewGuid().ToString()
$tecnicoRol = $rolesResult.Content | Where-Object { $_.nombre -like "*ecnico*" } | Select-Object -First 1
$createUsuarioRequest = @{
    id = $usuarioId
    email = "test.tecnico.$(Get-Random)@repapp.com"
    password = "Test123!"
    nombre = "Test"
    apellido = "Tecnico"
    rolId = $tecnicoRol.id
}
$createUsuarioResult = Invoke-ApiRequest -Method "POST" -Endpoint "/api/v1/usuarios" -Body $createUsuarioRequest -AccessToken $accessToken
if ($createUsuarioResult.Success -and $createUsuarioResult.StatusCode -eq 201) {
    Write-Host "[PASS] Create usuario successful" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Create usuario failed: $($createUsuarioResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 12: Update Usuario
Write-Host "Test 12: Update Usuario" -ForegroundColor Yellow
$updateUsuarioResult = Invoke-ApiRequest -Method "PUT" -Endpoint "/api/v1/usuarios/$usuarioId" -Body @{ nombre = "Test Updated" } -AccessToken $accessToken
if ($updateUsuarioResult.Success -and $updateUsuarioResult.StatusCode -eq 200) {
    Write-Host "[PASS] Update usuario successful" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Update usuario failed: $($updateUsuarioResult.Error)" -ForegroundColor Red
}
Write-Host ""

# Test 13: Logout
Write-Host "Test 13: Authentication - Logout" -ForegroundColor Yellow
Start-Sleep -Seconds 2
$logoutResult = Invoke-ApiRequest -Method "POST" -Endpoint "/api/v1/auth/logout" -Body @{ refreshToken = $refreshToken }
if ($logoutResult.Success -and $logoutResult.StatusCode -eq 200) {
    Write-Host "[PASS] Logout successful" -ForegroundColor Green
} else {
    Write-Host "[FAIL] Logout failed: $($logoutResult.Error)" -ForegroundColor Red
}
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Testing Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
