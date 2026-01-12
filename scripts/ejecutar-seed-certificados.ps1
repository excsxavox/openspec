# Script para ejecutar seed-certificados.sql en Azure SQL Database
# Uso: .\ejecutar-seed-certificados.ps1

$Server = "srdbnexsadev.database.windows.net"
$Database = "DB-ventas-nexsa"
$Username = "sqladminnexsadev"
$Password = "N3xs@Dev!2025_sql"
$SqlFile = "seed-certificados.sql"

Write-Host "🔄 Conectando a Azure SQL Database..." -ForegroundColor Cyan
Write-Host "   Servidor: $Server" -ForegroundColor Gray
Write-Host "   Base de datos: $Database" -ForegroundColor Gray

# Verificar que el archivo SQL existe
if (-not (Test-Path $SqlFile)) {
    Write-Host "❌ Error: No se encuentra el archivo $SqlFile" -ForegroundColor Red
    exit 1
}

try {
    # Ejecutar con sqlcmd
    sqlcmd -S $Server -d $Database -U $Username -P $Password -i $SqlFile -I
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Script ejecutado exitosamente" -ForegroundColor Green
        Write-Host "✅ Catálogo CERTIFICADOS creado con 16 variables" -ForegroundColor Green
    } else {
        Write-Host "❌ Error al ejecutar el script (código: $LASTEXITCODE)" -ForegroundColor Red
    }
} catch {
    Write-Host "❌ Error: $_" -ForegroundColor Red
    Write-Host ""
    Write-Host "💡 Alternativas:" -ForegroundColor Yellow
    Write-Host "   1. Usar SQL Server Management Studio (SSMS)" -ForegroundColor Gray
    Write-Host "   2. Usar Azure Data Studio" -ForegroundColor Gray
    Write-Host "   3. Copiar el contenido del SQL y ejecutarlo manualmente" -ForegroundColor Gray
}

