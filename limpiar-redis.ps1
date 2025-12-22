# Script para limpiar Redis en diferentes configuraciones

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Limpieza de Redis - Opciones" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Opción 1: Docker
Write-Host "Opción 1: Redis en Docker" -ForegroundColor Yellow
Write-Host "docker exec -it redis redis-cli FLUSHALL" -ForegroundColor Green
Write-Host ""

# Opción 2: Redis local con StackExchange.Redis desde C#
Write-Host "Opción 2: Desde la API de Catalogos (mas confiable)" -ForegroundColor Yellow
Write-Host "1. Iniciar la API" -ForegroundColor White
Write-Host "2. Llamar a: POST http://localhost:7006/api/catalogos/v1/limpiar-cache" -ForegroundColor Green
Write-Host "   (Si existe este endpoint)" -ForegroundColor Gray
Write-Host ""

# Opción 3: PowerShell con .NET
Write-Host "Opción 3: Script PowerShell con StackExchange.Redis" -ForegroundColor Yellow
$scriptContent = @'
# Requiere: Install-Package StackExchange.Redis en un proyecto .NET
# Y luego referenciar la DLL

Write-Host "Intentando conectar a Redis en localhost:6379..."
try {
    Add-Type -Path "ruta\a\StackExchange.Redis.dll"
    $redis = [StackExchange.Redis.ConnectionMultiplexer]::Connect("localhost:6379")
    $db = $redis.GetDatabase()
    $redis.GetServer("localhost:6379").FlushAllDatabases()
    Write-Host "✅ Redis limpiado exitosamente" -ForegroundColor Green
    $redis.Dispose()
} catch {
    Write-Host "❌ Error: $_" -ForegroundColor Red
}
'@
Write-Host $scriptContent -ForegroundColor Gray
Write-Host ""

# Opción 4: Verificar conexión a Redis
Write-Host "Opción 4: Verificar si Redis está corriendo" -ForegroundColor Yellow
Write-Host 'Test-NetConnection -ComputerName localhost -Port 6379' -ForegroundColor Green
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Ejecutando verificación de Redis..." -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan

$result = Test-NetConnection -ComputerName localhost -Port 6379 -WarningAction SilentlyContinue

if ($result.TcpTestSucceeded) {
    Write-Host "✅ Redis está corriendo en localhost:6379" -ForegroundColor Green
    Write-Host ""
    Write-Host "Para limpiar Redis, usa una de estas opciones:" -ForegroundColor Yellow
    Write-Host "1. Docker: docker exec -it <nombre-contenedor> redis-cli FLUSHALL" -ForegroundColor White
    Write-Host "2. Detener la API y borrar datos manualmente" -ForegroundColor White
    Write-Host "3. Crear endpoint de limpieza en la API" -ForegroundColor White
} else {
    Write-Host "❌ Redis NO está corriendo en localhost:6379" -ForegroundColor Red
    Write-Host ""
    Write-Host "Para iniciar Redis:" -ForegroundColor Yellow
    Write-Host "Docker: docker run -d --name redis -p 6379:6379 redis:latest" -ForegroundColor Green
}

