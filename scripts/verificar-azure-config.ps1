Write-Host "`n============================================" -ForegroundColor Cyan
Write-Host "   VERIFICACION AZURE REDIS + KEY VAULT" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan

# Leer appsettings.Development.json
$appSettings = Get-Content "src/saludsa-catalogos-api/SaludSa.Catalogos.Api/appsettings.Development.json" | ConvertFrom-Json

Write-Host "`n1. Configuracion Key Vault:" -ForegroundColor Yellow
Write-Host "   URL: $($appSettings.KeyVault.UrlKeyVault)" -ForegroundColor Gray
Write-Host "   TenantId: $($appSettings.KeyVault.TenantId)" -ForegroundColor Gray
Write-Host "   ClientId: $($appSettings.KeyVault.ClientId)" -ForegroundColor Gray
Write-Host "   Redis Secret Name: $($appSettings.KeyVault.RedisConnectionSecret)" -ForegroundColor Gray

Write-Host "`n2. Redis ConnectionString local:" -ForegroundColor Yellow
$redisConn = $appSettings.ConnectionStrings.Redis
if ([string]::IsNullOrWhiteSpace($redisConn)) {
    Write-Host "   VACIO (correcto, debe venir de Key Vault)" -ForegroundColor Green
} else {
    Write-Host "   Configurado: $redisConn" -ForegroundColor Cyan
}

Write-Host "`n3. Precarga automatica:" -ForegroundColor Yellow
Write-Host "   Habilitada: $($appSettings.Precarga.HabilitarPrecargaAutomatica)" -ForegroundColor Gray
Write-Host "   Limpiar antes: $($appSettings.Precarga.LimpiarCacheAntesDePrecarga)" -ForegroundColor Gray
Write-Host "   Renovacion periodica: $($appSettings.Precarga.HabilitarRenovacionPeriodica)" -ForegroundColor Gray

Write-Host "`n4. Verificando el servicio..." -ForegroundColor Yellow
try {
    $health = Invoke-RestMethod -Uri "http://localhost:7006/api/salud/v1" -Method Get -ErrorAction Stop
    Write-Host "   OK Servicio disponible (v$($health.version))" -ForegroundColor Green
    
    # Intentar obtener un catalogo simple
    Write-Host "`n5. Probando consulta a Redis..." -ForegroundColor Yellow
    try {
        $provincias = Invoke-RestMethod -Uri "http://localhost:7006/api/catalogos/v1/catalogo/provincias" -Method Get -ErrorAction Stop
        Write-Host "   OK Redis funciona: $($provincias.datos.Count) provincias" -ForegroundColor Green
    } catch {
        $statusCode = $_.Exception.Response.StatusCode.value__
        $errorMsg = $_.ErrorDetails.Message
        Write-Host "   X Error $statusCode consultando Redis" -ForegroundColor Red
        if ($errorMsg) {
            $errorJson = $errorMsg | ConvertFrom-Json
            Write-Host "   Mensaje: $($errorJson.resultado.mensaje)" -ForegroundColor Yellow
        }
    }
    
} catch {
    Write-Host "   X Servicio NO disponible" -ForegroundColor Red
    Write-Host "   Accion: Inicia el servicio primero" -ForegroundColor Yellow
}

Write-Host "`n============================================" -ForegroundColor Cyan
Write-Host "DIAGNOSTICO:" -ForegroundColor Cyan
Write-Host "- Si Redis esta vacio, revisa logs de inicio del servicio" -ForegroundColor Gray
Write-Host "- Busca mensajes de error de Key Vault o Affinity API" -ForegroundColor Gray
Write-Host "- Verifica que el Service Principal tenga acceso a Key Vault" -ForegroundColor Gray
Write-Host "============================================`n" -ForegroundColor Cyan

