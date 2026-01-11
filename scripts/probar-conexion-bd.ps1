# Script para probar la conexión a la base de datos y mostrar credenciales
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "CREDENCIALES DE BASE DE DATOS" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Credenciales desde appsettings.json (Producción)
Write-Host "CONFIGURACIÓN PRODUCCIÓN (appsettings.json):" -ForegroundColor Green
Write-Host "  Servidor: srdbnexsadev.database.windows.net" -ForegroundColor White
Write-Host "  Puerto: 1433" -ForegroundColor White
Write-Host "  Base de Datos: DB-ventas-nexsa" -ForegroundColor White
Write-Host "  Usuario: sqladminnexsadev" -ForegroundColor White
Write-Host "  Contraseña: N3xs@Dev!2025_sql" -ForegroundColor White
Write-Host ""

# Credenciales desde appsettings.Development.json (Desarrollo)
Write-Host "CONFIGURACIÓN DESARROLLO (appsettings.Development.json):" -ForegroundColor Green
Write-Host "  Servidor: srdbnexsadev.database.windows.net" -ForegroundColor White
Write-Host "  Base de Datos: DB-ventas-nexsa" -ForegroundColor White
Write-Host "  Usuario: sqladminnexsadev" -ForegroundColor White
Write-Host "  Contraseña: N3xs@Dev!2025_sql" -ForegroundColor White
Write-Host ""

# Cadena de conexión completa
Write-Host "CADENA DE CONEXIÓN (Producción):" -ForegroundColor Yellow
Write-Host "Server=tcp:srdbnexsadev.database.windows.net,1433;Initial Catalog=DB-ventas-nexsa;Persist Security Info=False;User ID=sqladminnexsadev;Password=N3xs@Dev!2025_sql;MultipleActiveResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;" -ForegroundColor Gray
Write-Host ""

Write-Host "CADENA DE CONEXIÓN (Desarrollo):" -ForegroundColor Yellow
Write-Host "Server=srdbnexsadev.database.windows.net;Database=DB-ventas-nexsa;User ID=sqladminnexsadev;Password=N3xs@Dev!2025_sql;Encrypt=True;TrustServerCertificate=False;MultipleActiveResultSets=False;" -ForegroundColor Gray
Write-Host ""

# Intentar probar la conexión
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "PROBANDO CONEXIÓN..." -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

$connectionString = "Server=srdbnexsadev.database.windows.net;Database=DB-ventas-nexsa;User ID=sqladminnexsadev;Password=N3xs@Dev!2025_sql;Encrypt=True;TrustServerCertificate=False;Connection Timeout=10;"

try {
    # Verificar si SqlClient está disponible
    $sqlClientAvailable = [System.Reflection.Assembly]::LoadWithPartialName("System.Data.SqlClient")
    
    if ($sqlClientAvailable) {
        $connection = New-Object System.Data.SqlClient.SqlConnection($connectionString)
        $connection.Open()
        Write-Host "✓ Conexión exitosa a la base de datos!" -ForegroundColor Green
        Write-Host "  Base de datos: $($connection.Database)" -ForegroundColor White
        Write-Host "  Servidor: $($connection.DataSource)" -ForegroundColor White
        Write-Host "  Estado: $($connection.State)" -ForegroundColor White
        $connection.Close()
    } else {
        Write-Host "⚠ No se pudo cargar System.Data.SqlClient" -ForegroundColor Yellow
        Write-Host "  Puedes probar la conexión manualmente con:" -ForegroundColor White
        Write-Host "  - SQL Server Management Studio (SSMS)" -ForegroundColor Gray
        Write-Host "  - Azure Data Studio" -ForegroundColor Gray
        Write-Host "  - Visual Studio Server Explorer" -ForegroundColor Gray
    }
} catch {
    Write-Host "✗ Error al conectar: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
    Write-Host "Verifica:" -ForegroundColor Yellow
    Write-Host "  1. Que el servidor esté accesible desde tu red" -ForegroundColor White
    Write-Host "  2. Que tu IP esté permitida en el firewall de Azure SQL" -ForegroundColor White
    Write-Host "  3. Que las credenciales sean correctas" -ForegroundColor White
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "INSTRUCCIONES PARA CONECTAR:" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "SQL Server Management Studio (SSMS):" -ForegroundColor Green
Write-Host "  Servidor: srdbnexsadev.database.windows.net,1433" -ForegroundColor White
Write-Host "  Autenticación: SQL Server Authentication" -ForegroundColor White
Write-Host "  Login: sqladminnexsadev" -ForegroundColor White
Write-Host "  Password: N3xs@Dev!2025_sql" -ForegroundColor White
Write-Host ""
Write-Host "Azure Data Studio:" -ForegroundColor Green
Write-Host "  Connection Type: Microsoft SQL Server" -ForegroundColor White
Write-Host "  Server: srdbnexsadev.database.windows.net" -ForegroundColor White
Write-Host "  Authentication type: SQL Login" -ForegroundColor White
Write-Host "  User name: sqladminnexsadev" -ForegroundColor White
Write-Host "  Password: N3xs@Dev!2025_sql" -ForegroundColor White
Write-Host ""
