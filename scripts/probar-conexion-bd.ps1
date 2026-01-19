# Script para probar la conexión a la base de datos y mostrar credenciales
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "CREDENCIALES DE BASE DE DATOS" -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Credenciales desde variables de entorno
$dbServer = $env:DB_SERVER ?? "srdbnexsadev.database.windows.net"
$dbDatabase = $env:DB_DATABASE ?? "DB-ventas-nexsa"
$dbUser = $env:DB_USER ?? "sqladminnexsadev"
$dbPassword = $env:DB_PASSWORD

Write-Host "CONFIGURACIÓN (Variables de Entorno):" -ForegroundColor Green
Write-Host "  Servidor: $dbServer" -ForegroundColor White
Write-Host "  Puerto: 1433" -ForegroundColor White
Write-Host "  Base de Datos: $dbDatabase" -ForegroundColor White
Write-Host "  Usuario: $dbUser" -ForegroundColor White
if ([string]::IsNullOrWhiteSpace($dbPassword)) {
    Write-Host "  Contraseña: [NO CONFIGURADA - Usar variable DB_PASSWORD]" -ForegroundColor Yellow
} else {
    Write-Host "  Contraseña: [CONFIGURADA]" -ForegroundColor Green
}
Write-Host ""
Write-Host "NOTA: Las credenciales deben configurarse mediante variables de entorno:" -ForegroundColor Yellow
Write-Host '  $env:DB_SERVER = "srdbnexsadev.database.windows.net"' -ForegroundColor Gray
Write-Host '  $env:DB_DATABASE = "DB-ventas-nexsa"' -ForegroundColor Gray
Write-Host '  $env:DB_USER = "sqladminnexsadev"' -ForegroundColor Gray
Write-Host '  $env:DB_PASSWORD = "tu_password"' -ForegroundColor Gray
Write-Host ""

# Intentar probar la conexión
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "PROBANDO CONEXIÓN..." -ForegroundColor Yellow
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if ([string]::IsNullOrWhiteSpace($dbPassword)) {
    Write-Host "ERROR: La variable de entorno DB_PASSWORD no está configurada" -ForegroundColor Red
    Write-Host "Configura la variable antes de probar la conexión" -ForegroundColor Yellow
    exit 1
}

$connectionString = "Server=$dbServer;Database=$dbDatabase;User ID=$dbUser;Password=$dbPassword;Encrypt=True;TrustServerCertificate=False;Connection Timeout=10;"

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
Write-Host "  Servidor: $dbServer,1433" -ForegroundColor White
Write-Host "  Autenticación: SQL Server Authentication" -ForegroundColor White
Write-Host "  Login: $dbUser" -ForegroundColor White
Write-Host "  Password: [Usar variable DB_PASSWORD]" -ForegroundColor Yellow
Write-Host ""
Write-Host "Azure Data Studio:" -ForegroundColor Green
Write-Host "  Connection Type: Microsoft SQL Server" -ForegroundColor White
Write-Host "  Server: $dbServer" -ForegroundColor White
Write-Host "  Authentication type: SQL Login" -ForegroundColor White
Write-Host "  User name: $dbUser" -ForegroundColor White
Write-Host "  Password: [Usar variable DB_PASSWORD]" -ForegroundColor Yellow
Write-Host ""
