# ============================================
# Script PowerShell para ejecutar crear-esquema-requerimientos.sql
# Este script divide el archivo SQL en batches y los ejecuta secuencialmente
# ============================================

param(
    [string]$ServerName = "localhost",
    [string]$Username = "",
    [string]$Password = ""
)

$ErrorActionPreference = "Stop"

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Ejecutando script de creación de esquema Requerimientos" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan

# Leer el archivo SQL
$scriptPath = Join-Path $PSScriptRoot "crear-esquema-requerimientos.sql"
$sqlContent = Get-Content $scriptPath -Raw

# Dividir por GO
$batches = $sqlContent -split "\r?\nGO\r?\n"

# Construir el comando sqlcmd
$sqlcmdArgs = @(
    "-S", $ServerName,
    "-d", "master"
)

if ($Username -and $Password) {
    $sqlcmdArgs += "-U", $Username
    $sqlcmdArgs += "-P", $Password
} else {
    $sqlcmdArgs += "-E"  # Autenticación Windows
}

$sqlcmdArgs += "-i", $scriptPath

Write-Host "Ejecutando script con sqlcmd..." -ForegroundColor Yellow
Write-Host "Servidor: $ServerName" -ForegroundColor Gray

try {
    & sqlcmd @sqlcmdArgs
    Write-Host "`n============================================" -ForegroundColor Green
    Write-Host "Script ejecutado exitosamente" -ForegroundColor Green
    Write-Host "============================================" -ForegroundColor Green
}
catch {
    Write-Host "`n============================================" -ForegroundColor Red
    Write-Host "Error al ejecutar el script:" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host "============================================" -ForegroundColor Red
    exit 1
}
