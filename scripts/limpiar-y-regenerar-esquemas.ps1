# Script para limpiar y regenerar esquemas Clientes y Ventas
param(
    [string]$ConnectionString = "Server=tcp:srdbnexsadev.database.windows.net,1433;Initial Catalog=DB-ventas-nexsa;Persist Security Info=False;User ID=sqladminnexsadev;Password=N3xs@Dev!2025_sql;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
)

$ErrorActionPreference = "Stop"

Write-Host "=========================================" -ForegroundColor Cyan
Write-Host "Limpiando esquemas Clientes y Ventas" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

# Extraer información de la cadena de conexión
$server = ($ConnectionString -split 'Server=')[1] -split ',1433' | Select-Object -First 1
$database = ($ConnectionString -split 'Initial Catalog=')[1] -split ';' | Select-Object -First 1
$user = ($ConnectionString -split 'User ID=')[1] -split ';' | Select-Object -First 1
$password = ($ConnectionString -split 'Password=')[1] -split ';' | Select-Object -First 1

Write-Host "Servidor: $server" -ForegroundColor Yellow
Write-Host "Base de datos: $database" -ForegroundColor Yellow

# Script SQL para limpiar esquemas
$sqlScript = @"
-- Eliminar foreign keys primero
DECLARE @sql NVARCHAR(MAX) = ''

SELECT @sql += 'ALTER TABLE [' + OBJECT_SCHEMA_NAME(parent_object_id) + '].[' + OBJECT_NAME(parent_object_id) + '] DROP CONSTRAINT [' + name + '];' + CHAR(13)
FROM sys.foreign_keys
WHERE referenced_object_id IN (
    SELECT object_id FROM sys.tables WHERE schema_id IN (
        SELECT schema_id FROM sys.schemas WHERE name IN ('Clientes', 'Ventas')
    )
)

EXEC sp_executesql @sql

-- Eliminar tablas
IF EXISTS (SELECT * FROM sys.tables WHERE schema_id = SCHEMA_ID('Clientes'))
BEGIN
    DROP TABLE [Clientes].[Contactos]
    DROP TABLE [Clientes].[Clientes]
    DROP TABLE [Clientes].[Personas]
END

IF EXISTS (SELECT * FROM sys.tables WHERE schema_id = SCHEMA_ID('Ventas'))
BEGIN
    DROP TABLE [Ventas].[Inmuebles]
    DROP TABLE [Ventas].[MetodosPago]
    DROP TABLE [Ventas].[Documentos]
    DROP TABLE [Ventas].[Ventas]
END

-- Eliminar esquemas
IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Clientes')
    DROP SCHEMA [Clientes]

IF EXISTS (SELECT * FROM sys.schemas WHERE name = 'Ventas')
    DROP SCHEMA [Ventas]

PRINT 'Esquemas Clientes y Ventas eliminados correctamente'
"@

# Guardar script temporal
$tempScript = [System.IO.Path]::GetTempFileName() + ".sql"
$sqlScript | Out-File -FilePath $tempScript -Encoding UTF8

Write-Host "`nEjecutando limpieza de esquemas..." -ForegroundColor Yellow

# Ejecutar script SQL
$sqlcmdPath = "sqlcmd"
if (-not (Get-Command $sqlcmdPath -ErrorAction SilentlyContinue)) {
    $sqlcmdPath = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\sqlcmd.exe"
}

$sqlcmdArgs = @(
    "-S", "$server,1433"
    "-d", $database
    "-U", $user
    "-P", $password
    "-i", $tempScript
    "-C"
)

try {
    & $sqlcmdPath $sqlcmdArgs
    Write-Host "`nLimpieza completada exitosamente" -ForegroundColor Green
} catch {
    Write-Host "`nError al ejecutar limpieza: $_" -ForegroundColor Red
    exit 1
} finally {
    Remove-Item $tempScript -ErrorAction SilentlyContinue
}

Write-Host "`n=========================================" -ForegroundColor Cyan
Write-Host "Aplicando migraciones" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan

# Aplicar migraciones
$projectPath = Join-Path $PSScriptRoot "..\src\saludsa-ventas-api\SaludSa.Ventas.Infraestructura"
Set-Location $projectPath

Write-Host "`nAplicando migraciones de Ventas..." -ForegroundColor Yellow
dotnet ef database update --context VentasDbContext --startup-project ..\SaludSa.Ventas.Api\SaludSa.Ventas.Api.csproj

if ($LASTEXITCODE -eq 0) {
    Write-Host "`nMigraciones aplicadas exitosamente" -ForegroundColor Green
} else {
    Write-Host "`nError al aplicar migraciones" -ForegroundColor Red
    exit 1
}

Write-Host "`n=========================================" -ForegroundColor Cyan
Write-Host "Proceso completado" -ForegroundColor Cyan
Write-Host "=========================================" -ForegroundColor Cyan
