Write-Host "`n====================================" -ForegroundColor Cyan
Write-Host "   DIAGNOSTICO REDIS - CATALOGOS" -ForegroundColor Cyan
Write-Host "====================================" -ForegroundColor Cyan

# 1. Verificar si el servicio esta corriendo
Write-Host "`n1. Verificando servicio..." -ForegroundColor Yellow
try {
    $health = Invoke-RestMethod -Uri "http://localhost:7006/api/salud/v1" -Method Get -ErrorAction Stop
    Write-Host "   OK Servicio CORRIENDO" -ForegroundColor Green
    Write-Host "     Version: $($health.version)" -ForegroundColor Gray
} catch {
    Write-Host "   X Servicio NO DISPONIBLE" -ForegroundColor Red
    Write-Host "   Accion: Inicia el servicio con 'dotnet run'" -ForegroundColor Yellow
    exit 1
}

# 2. Verificar si la precarga esta completa
Write-Host "`n2. Verificando precarga..." -ForegroundColor Yellow
try {
    $ready = Invoke-RestMethod -Uri "http://localhost:7006/api/salud/v1/ready" -Method Get -ErrorAction Stop
    Write-Host "   OK PRECARGA COMPLETADA" -ForegroundColor Green
    Write-Host "     Fecha: $($ready.fechaPrecarga)" -ForegroundColor Gray
    
    # 3. Verificar data en Redis
    Write-Host "`n3. Verificando data en Redis..." -ForegroundColor Yellow
    try {
        $provincias = Invoke-RestMethod -Uri "http://localhost:7006/api/catalogos/v1/catalogo/provincias" -Method Get -ErrorAction Stop
        if ($provincias.datos -and $provincias.datos.Count -gt 0) {
            Write-Host "   OK Redis tiene data: $($provincias.datos.Count) provincias" -ForegroundColor Green
            
            # 4. Verificar empresas
            $empresas = Invoke-RestMethod -Uri "http://localhost:7006/api/catalogos/v1/catalogo/empresas" -Method Get -ErrorAction Stop
            Write-Host "   OK Empresas disponibles: $($empresas.datos.Count)" -ForegroundColor Green
            
            # Mostrar IDs de sponsors
            Write-Host "`n4. Sponsors disponibles:" -ForegroundColor Yellow
            $empresas.datos | Where-Object { $_.is_sponsor -eq $true } | ForEach-Object {
                Write-Host "     - Sponsor ID: $($_.id) | Nombre: $($_.name)" -ForegroundColor Cyan
            }
            
        } else {
            Write-Host "   X Redis esta VACIO" -ForegroundColor Red
            Write-Host "   Accion: Reinicia el servicio para forzar precarga" -ForegroundColor Yellow
        }
    } catch {
        Write-Host "   X Error consultando catalogos" -ForegroundColor Red
    }
    
} catch {
    $statusCode = $_.Exception.Response.StatusCode.value__
    if ($statusCode -eq 503) {
        Write-Host "   ESPERA: PRECARGA EN PROGRESO" -ForegroundColor Yellow
        Write-Host "   Accion: Espera 1-2 minutos y vuelve a intentar" -ForegroundColor Yellow
    } else {
        Write-Host "   X Error en readiness check" -ForegroundColor Red
    }
}

Write-Host "`n====================================" -ForegroundColor Cyan
