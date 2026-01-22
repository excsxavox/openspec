# Script para eliminar tablas reemplazadas por la nueva arquitectura
# Uso: .\scripts\eliminar-tablas-reemplazadas.ps1

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "ELIMINACIÓN DE TABLAS REEMPLAZADAS" -ForegroundColor Yellow
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Cadena de conexión - Usar variables de entorno para credenciales
if ($null -eq $env:DB_SERVER) { $dbServer = "srdbnexsadev.database.windows.net" } else { $dbServer = $env:DB_SERVER }
if ($null -eq $env:DB_DATABASE) { $dbDatabase = "DB-ventas-nexsa" } else { $dbDatabase = $env:DB_DATABASE }
if ($null -eq $env:DB_USER) { $dbUser = "sqladminnexsadev" } else { $dbUser = $env:DB_USER }
$dbPassword = $env:DB_PASSWORD

if ([string]::IsNullOrWhiteSpace($dbPassword)) {
    Write-Host "ERROR: La variable de entorno DB_PASSWORD no está configurada" -ForegroundColor Red
    Write-Host "Configura la variable de entorno antes de ejecutar este script:" -ForegroundColor Yellow
    Write-Host '  $env:DB_PASSWORD = "tu_password_aqui"' -ForegroundColor Gray
    exit 1
}

Write-Host "Base de datos: $dbDatabase" -ForegroundColor Yellow
Write-Host "Servidor: $dbServer" -ForegroundColor Yellow
Write-Host ""

# Ruta del script SQL
$scriptPath = Join-Path $PSScriptRoot "eliminar-tablas-reemplazadas.sql"

if (-not (Test-Path $scriptPath)) {
    Write-Host "ERROR: No se encontró el archivo $scriptPath" -ForegroundColor Red
    exit 1
}

Write-Host "Ejecutando script SQL..." -ForegroundColor Yellow

# Ejecutar script SQL usando sqlcmd
$sqlcmdPath = "sqlcmd"
if (-not (Get-Command $sqlcmdPath -ErrorAction SilentlyContinue)) {
    $sqlcmdPath = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\sqlcmd.exe"
    if (-not (Test-Path $sqlcmdPath)) {
        Write-Host "ERROR: No se encontró sqlcmd. Instala SQL Server Command Line Utilities." -ForegroundColor Red
        exit 1
    }
}

$sqlcmdArgs = @(
    "-S", "$dbServer,1433"
    "-d", $dbDatabase
    "-U", $dbUser
    "-P", $dbPassword
    "-i", $scriptPath
    "-C"
)

& $sqlcmdPath $sqlcmdArgs

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "===========================================" -ForegroundColor Cyan
    Write-Host "✓ Eliminación completada exitosamente" -ForegroundColor Green
    Write-Host "===========================================" -ForegroundColor Cyan
} else {
    Write-Host ""
    Write-Host "ERROR: El script SQL falló con código de salida $LASTEXITCODE" -ForegroundColor Red
    exit 1
}
