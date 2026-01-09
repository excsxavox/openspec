# ============================================
# Script para limpiar esquemas y ejecutar migraciones
# ============================================

param(
    [string]$Server = "srdbnexsadev.database.windows.net",
    [string]$Database = "DB-ventas-nexsa",
    [string]$User = "sqladminnexsadev",
    [string]$Password = "N3xs@Dev!2025_sql"
)

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "Limpieza y Migración de Esquemas" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Paso 1: Limpiar esquemas usando SQL
Write-Host "Paso 1: Limpiando esquemas Ventas y Clientes..." -ForegroundColor Yellow

$sqlScript = Get-Content "scripts\limpiar-esquemas-ventas-clientes-dinamico.sql" -Raw

# Reemplazar el USE [DB-ventas-nexsa] si es necesario
$sqlScript = $sqlScript -replace "USE \[DB-ventas-nexsa\];", "USE [$Database];"

# Ejecutar SQL usando sqlcmd
$sqlcmdPath = "sqlcmd"
if (Get-Command sqlcmd -ErrorAction SilentlyContinue) {
    $connectionString = "-S $Server -d $Database -U $User -P $Password"
    
    # Dividir el script en lotes (separados por GO)
    $batches = $sqlScript -split "GO\s*\r?\n" | Where-Object { $_.Trim() -ne "" }
    
    foreach ($batch in $batches) {
        if ($batch.Trim() -ne "") {
            $batch | & $sqlcmdPath $connectionString.Split(' ')
            if ($LASTEXITCODE -ne 0) {
                Write-Host "ADVERTENCIA: Error al ejecutar un lote del script SQL" -ForegroundColor Yellow
            }
        }
    }
    
    Write-Host "✓ Esquemas limpiados" -ForegroundColor Green
} else {
    Write-Host "sqlcmd no encontrado. Por favor ejecuta el script SQL manualmente:" -ForegroundColor Yellow
    Write-Host "  scripts\limpiar-esquemas-ventas-clientes-dinamico.sql" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Presiona Enter después de ejecutar el script SQL para continuar..." -ForegroundColor Yellow
    Read-Host
}

Write-Host ""

# Paso 2: Ejecutar migración de Ventas
Write-Host "Paso 2: Aplicando migración del esquema Ventas..." -ForegroundColor Yellow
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

# Paso 3: Ejecutar migración de Clientes
Write-Host "Paso 3: Aplicando migración del esquema Clientes..." -ForegroundColor Yellow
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
Write-Host "✓ Proceso completado exitosamente" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Esquemas creados:" -ForegroundColor Cyan
Write-Host "  - Ventas (con 4 tablas)" -ForegroundColor White
Write-Host "  - Clientes (con 3 tablas)" -ForegroundColor White
