# Script para aplicar migraciones de Ventas y Clientes
# Uso: .\scripts\aplicar-migraciones.ps1

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "Aplicando migraciones a la base de datos" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# 1. Migración del esquema Ventas
Write-Host "1. Aplicando migración del esquema Ventas..." -ForegroundColor Yellow
Set-Location "src\saludsa-ventas-api"
dotnet ef database update --project SaludSa.Ventas.Infraestructura --startup-project SaludSa.Ventas.Api --context VentasDbContext

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Falló la migración de Ventas" -ForegroundColor Red
    Set-Location ..\..
    exit 1
}

Write-Host "✓ Migración de Ventas aplicada correctamente" -ForegroundColor Green
Write-Host ""

# Volver a la raíz
Set-Location ..\..

# 2. Migración del esquema Clientes
Write-Host "2. Aplicando migración del esquema Clientes..." -ForegroundColor Yellow
Set-Location "src\saludsa-clientes-api"
dotnet ef database update --project SaludSa.Clientes.Infraestructura --startup-project SaludSa.Clientes.Api --context ClientesDbContext

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Falló la migración de Clientes" -ForegroundColor Red
    Set-Location ..\..
    exit 1
}

Write-Host "✓ Migración de Clientes aplicada correctamente" -ForegroundColor Green
Write-Host ""

# Volver a la raíz
Set-Location ..\..

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "✓ Todas las migraciones aplicadas exitosamente" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
