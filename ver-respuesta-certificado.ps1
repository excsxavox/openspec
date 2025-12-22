# Script para ver la respuesta RAW completa del endpoint de certificados

$baseUrl = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api"
$username = "Affinity2"
$password = "ZZ&Uh+q8AK_dPU"

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Ver Respuesta Completa de Certificado" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Autenticar
Write-Host "Autenticando..." -ForegroundColor Yellow
$authBody = @{
    Username = $username
    Password = $password
} | ConvertTo-Json

try {
    $authResponse = Invoke-RestMethod -Uri "$baseUrl/user/authenticate" -Method Post -Body $authBody -ContentType "application/json" -SkipCertificateCheck
    $token = $authResponse.token
    Write-Host "  Token OK!" -ForegroundColor Green
    Write-Host ""
} catch {
    Write-Host "  Error: $_" -ForegroundColor Red
    exit 1
}

# Consultar certificado
$headers = @{
    Authorization = "Bearer $token"
}

Write-Host "Consultando certificado de ejemplo..." -ForegroundColor Yellow
Write-Host "  client_type_id=1, plan_id=169, payment_type_id=1" -ForegroundColor White
Write-Host ""

try {
    $url = "$baseUrl/sales/certificate?client_type_id=1&plan_id=169&payment_type_id=1"
    $response = Invoke-RestMethod -Uri $url -Method Get -Headers $headers -SkipCertificateCheck
    
    Write-Host "==================================================" -ForegroundColor Green
    Write-Host "RESPUESTA COMPLETA (JSON)" -ForegroundColor Green
    Write-Host "==================================================" -ForegroundColor Green
    
    $jsonCompleto = $response | ConvertTo-Json -Depth 10
    Write-Host $jsonCompleto
    
    Write-Host ""
    Write-Host "==================================================" -ForegroundColor Cyan
    Write-Host "ESTRUCTURA DE LA RESPUESTA" -ForegroundColor Cyan
    Write-Host "==================================================" -ForegroundColor Cyan
    
    Write-Host "status: $($response.status)" -ForegroundColor White
    Write-Host "error: $($response.error)" -ForegroundColor White
    Write-Host "message: $($response.message)" -ForegroundColor White
    Write-Host ""
    
    if ($response.data) {
        Write-Host "data (propiedades):" -ForegroundColor Yellow
        $response.data.PSObject.Properties | ForEach-Object {
            $valorTipo = if ($_.Value -eq $null) { "null" } else { $_.Value.GetType().Name }
            $valorLongitud = if ($_.Value -is [string]) { " (longitud: $($_.Value.Length))" } else { "" }
            Write-Host "  - $($_.Name): $valorTipo$valorLongitud" -ForegroundColor White
        }
    } else {
        Write-Host "data: null o vacío" -ForegroundColor Red
    }
    
    Write-Host ""
    Write-Host "==================================================" -ForegroundColor Cyan
    
    # Guardar en archivo
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $archivo = "respuesta-certificado-$timestamp.json"
    $jsonCompleto | Out-File -FilePath $archivo -Encoding UTF8
    
    Write-Host "Respuesta guardada en: $archivo" -ForegroundColor Green
    
} catch {
    Write-Host "Error al consultar: $_" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
}

