# Script para ejecutar migraciones de refinamiento de Intervinientes
# Uso: .\scripts\ejecutar-migracion-intervinientes.ps1
# 
# Este script ejecuta:
# 1. migracion-refinamiento-ventas.sql - Renombra Personas a Intervinientes y otros cambios
# 2. migracion-campos-nullable-intervinientes.sql - Hace nullable NumeroIdentificacion, Nombres, Apellidos

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "EJECUTANDO MIGRACIONES DE INTERVINIENTES" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Configuración de conexión
$Server = "srdbnexsadev.database.windows.net"
$Database = "DB-ventas-nexsa"
$Username = "sqladminnexsadev"
$Password = "N3xs@Dev!2025_sql"

Write-Host "Servidor: $Server" -ForegroundColor Yellow
Write-Host "Base de datos: $Database" -ForegroundColor Yellow
Write-Host ""

# Verificar si sqlcmd está disponible
$sqlcmdPath = "sqlcmd"
if (-not (Get-Command $sqlcmdPath -ErrorAction SilentlyContinue)) {
    # Intentar ruta común de SQL Server
    $sqlcmdPath = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\170\Tools\Binn\sqlcmd.exe"
    if (-not (Test-Path $sqlcmdPath)) {
        $sqlcmdPath = "C:\Program Files\Microsoft SQL Server\Client SDK\ODBC\160\Tools\Binn\sqlcmd.exe"
    }
}

if (-not (Test-Path $sqlcmdPath) -and -not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
    Write-Host "ERROR: sqlcmd no encontrado. Intentando usar Invoke-Sqlcmd..." -ForegroundColor Yellow
    
    # Intentar usar Invoke-Sqlcmd (requiere módulo SqlServer)
    try {
        Import-Module SqlServer -ErrorAction Stop
        
        # Ejecutar primera migración
        Write-Host ""
        Write-Host "1. Ejecutando migracion-refinamiento-ventas.sql..." -ForegroundColor Yellow
        $sqlFile1 = Join-Path $PSScriptRoot "migracion-refinamiento-ventas.sql"
        $sqlContent1 = Get-Content $sqlFile1 -Raw
        
        # Reemplazar COMMIT TRANSACTION; al final para ejecutarlo automáticamente
        $sqlContent1 = $sqlContent1 -replace "COMMIT TRANSACTION;", "COMMIT TRANSACTION;"
        
        Invoke-Sqlcmd -ServerInstance $Server -Database $Database -Username $Username -Password $Password -Query $sqlContent1 -ErrorAction Stop
        Write-Host "   ✓ Migración 1 completada" -ForegroundColor Green
        
        # Ejecutar segunda migración
        Write-Host ""
        Write-Host "2. Ejecutando migracion-campos-nullable-intervinientes.sql..." -ForegroundColor Yellow
        $sqlFile2 = Join-Path $PSScriptRoot "migracion-campos-nullable-intervinientes.sql"
        $sqlContent2 = Get-Content $sqlFile2 -Raw
        
        # Reemplazar COMMIT TRANSACTION; al final para ejecutarlo automáticamente
        $sqlContent2 = $sqlContent2 -replace "COMMIT TRANSACTION;", "COMMIT TRANSACTION;"
        
        Invoke-Sqlcmd -ServerInstance $Server -Database $Database -Username $Username -Password $Password -Query $sqlContent2 -ErrorAction Stop
        Write-Host "   ✓ Migración 2 completada" -ForegroundColor Green
        
    } catch {
        Write-Host "ERROR: No se pudo ejecutar con Invoke-Sqlcmd: $($_.Exception.Message)" -ForegroundColor Red
        Write-Host ""
        Write-Host "Por favor ejecuta los scripts manualmente:" -ForegroundColor Yellow
        Write-Host "  1. scripts\migracion-refinamiento-ventas.sql" -ForegroundColor White
        Write-Host "  2. scripts\migracion-campos-nullable-intervinientes.sql" -ForegroundColor White
        exit 1
    }
} else {
    # Usar sqlcmd
    Write-Host "Usando sqlcmd para ejecutar las migraciones..." -ForegroundColor Yellow
    Write-Host ""
    
    # Ejecutar primera migración
    Write-Host "1. Ejecutando migracion-refinamiento-ventas.sql..." -ForegroundColor Yellow
    $sqlFile1 = Join-Path $PSScriptRoot "migracion-refinamiento-ventas.sql"
    
    # Leer el contenido y agregar COMMIT TRANSACTION al final si no está
    $sqlContent1 = Get-Content $sqlFile1 -Raw
    if ($sqlContent1 -notmatch "COMMIT TRANSACTION") {
        $sqlContent1 += "`nCOMMIT TRANSACTION;"
    }
    
    # Guardar temporalmente con COMMIT
    $tempFile1 = Join-Path $env:TEMP "migracion-refinamiento-ventas-temp.sql"
    $sqlContent1 | Out-File -FilePath $tempFile1 -Encoding UTF8
    
    try {
        if (Get-Command sqlcmd -ErrorAction SilentlyContinue) {
            sqlcmd -S $Server -d $Database -U $Username -P $Password -i $tempFile1 -I
        } else {
            & $sqlcmdPath -S $Server -d $Database -U $Username -P $Password -i $tempFile1 -I
        }
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "   ✓ Migración 1 completada" -ForegroundColor Green
        } else {
            Write-Host "   ✗ Error en migración 1 (código: $LASTEXITCODE)" -ForegroundColor Red
            Remove-Item $tempFile1 -ErrorAction SilentlyContinue
            exit 1
        }
    } catch {
        Write-Host "   ✗ Error ejecutando migración 1: $($_.Exception.Message)" -ForegroundColor Red
        Remove-Item $tempFile1 -ErrorAction SilentlyContinue
        exit 1
    } finally {
        Remove-Item $tempFile1 -ErrorAction SilentlyContinue
    }
    
    # Ejecutar segunda migración
    Write-Host ""
    Write-Host "2. Ejecutando migracion-campos-nullable-intervinientes.sql..." -ForegroundColor Yellow
    $sqlFile2 = Join-Path $PSScriptRoot "migracion-campos-nullable-intervinientes.sql"
    
    # Leer el contenido y agregar COMMIT TRANSACTION al final si no está
    $sqlContent2 = Get-Content $sqlFile2 -Raw
    if ($sqlContent2 -notmatch "COMMIT TRANSACTION") {
        $sqlContent2 += "`nCOMMIT TRANSACTION;"
    }
    
    # Guardar temporalmente con COMMIT
    $tempFile2 = Join-Path $env:TEMP "migracion-campos-nullable-intervinientes-temp.sql"
    $sqlContent2 | Out-File -FilePath $tempFile2 -Encoding UTF8
    
    try {
        if (Get-Command sqlcmd -ErrorAction SilentlyContinue) {
            sqlcmd -S $Server -d $Database -U $Username -P $Password -i $tempFile2 -I
        } else {
            & $sqlcmdPath -S $Server -d $Database -U $Username -P $Password -i $tempFile2 -I
        }
        
        if ($LASTEXITCODE -eq 0) {
            Write-Host "   ✓ Migración 2 completada" -ForegroundColor Green
        } else {
            Write-Host "   ✗ Error en migración 2 (código: $LASTEXITCODE)" -ForegroundColor Red
            Remove-Item $tempFile2 -ErrorAction SilentlyContinue
            exit 1
        }
    } catch {
        Write-Host "   ✗ Error ejecutando migración 2: $($_.Exception.Message)" -ForegroundColor Red
        Remove-Item $tempFile2 -ErrorAction SilentlyContinue
        exit 1
    } finally {
        Remove-Item $tempFile2 -ErrorAction SilentlyContinue
    }
}

Write-Host ""
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "✓ Todas las migraciones ejecutadas exitosamente" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Cambios aplicados:" -ForegroundColor Yellow
Write-Host "  - Tabla Personas renombrada a Intervinientes" -ForegroundColor White
Write-Host "  - Campos RazonSocial, NombreComercial, GiroNegocio agregados" -ForegroundColor White
Write-Host "  - Tabla Contactos actualizada (IdCatTipoContacto, Telefonos)" -ForegroundColor White
Write-Host "  - Índice único de NumeroCertificado eliminado" -ForegroundColor White
Write-Host "  - Campos NumeroIdentificacion, Nombres, Apellidos ahora son nullable" -ForegroundColor White
