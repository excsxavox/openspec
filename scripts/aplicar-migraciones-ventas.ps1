# Script para aplicar migraciones de Ventas a DB-ventas-nexsa
# Uso: .\scripts\aplicar-migraciones-ventas.ps1

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "Aplicando migraciones a DB-ventas-nexsa" -ForegroundColor Cyan
Write-Host "===========================================" -ForegroundColor Cyan
Write-Host ""

# Cadena de conexión - Usar variables de entorno para credenciales
$dbServer = $env:DB_SERVER ?? "srdbnexsadev.database.windows.net"
$dbDatabase = $env:DB_DATABASE ?? "DB-ventas-nexsa"
$dbUser = $env:DB_USER ?? "sqladminnexsadev"
$dbPassword = $env:DB_PASSWORD

if ([string]::IsNullOrWhiteSpace($dbPassword)) {
    Write-Host "ERROR: La variable de entorno DB_PASSWORD no está configurada" -ForegroundColor Red
    Write-Host "Configura la variable de entorno antes de ejecutar este script:" -ForegroundColor Yellow
    Write-Host '  $env:DB_PASSWORD = "tu_password_aqui"' -ForegroundColor Gray
    exit 1
}

$connectionString = "Server=$dbServer;Database=$dbDatabase;User ID=$dbUser;Password=$dbPassword;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=False;"

Write-Host "Base de datos: DB-ventas-nexsa" -ForegroundColor Yellow
Write-Host "Servidor: srdbnexsadev.database.windows.net" -ForegroundColor Yellow
Write-Host ""

# Navegar al directorio del proyecto
Set-Location "src\saludsa-ventas-api"

Write-Host "Aplicando migración del esquema Ventas y Clientes..." -ForegroundColor Yellow
dotnet ef database update --project "SaludSa.Ventas.Infraestructura\SaludSa.Ventas.Infraestructura.csproj" --startup-project "SaludSa.Ventas.Api\SaludSa.Ventas.Api.csproj" --context VentasDbContext --connection $connectionString

if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: Falló la migración" -ForegroundColor Red
    Set-Location ..\..
    exit 1
}

Write-Host "✓ Migración aplicada correctamente" -ForegroundColor Green
Write-Host ""

# Volver a la raíz
Set-Location ..\..

Write-Host "===========================================" -ForegroundColor Cyan
Write-Host "✓ Migraciones aplicadas exitosamente" -ForegroundColor Green
Write-Host "===========================================" -ForegroundColor Cyan
