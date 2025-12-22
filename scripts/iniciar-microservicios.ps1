# Script para iniciar ambos microservicios (Catalogos y Ventas)
# Uso: .\scripts\iniciar-microservicios.ps1

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "  Iniciando Microservicios - SaludSa API  " -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Obtener la ruta raíz del proyecto
$raizProyecto = Split-Path -Parent $PSScriptRoot

Write-Host "📂 Directorio del proyecto: $raizProyecto" -ForegroundColor Yellow
Write-Host ""

# Función para iniciar un microservicio en una nueva ventana de PowerShell
function Iniciar-Microservicio {
    param(
        [string]$Nombre,
        [string]$Ruta,
        [string]$Puerto,
        [string]$Color
    )
    
    $rutaCompleta = Join-Path $raizProyecto $Ruta
    
    if (Test-Path $rutaCompleta) {
        Write-Host "✅ Iniciando $Nombre en puerto $Puerto..." -ForegroundColor $Color
        
        # Iniciar en una nueva ventana de PowerShell
        Start-Process powershell -ArgumentList "-NoExit", "-Command", "cd '$rutaCompleta'; Write-Host '🚀 $Nombre' -ForegroundColor $Color; Write-Host 'Puerto: $Puerto' -ForegroundColor Yellow; Write-Host ''; dotnet run"
        
        Write-Host "   → Ventana abierta para $Nombre" -ForegroundColor Gray
    }
    else {
        Write-Host "❌ Error: No se encontró el directorio de $Nombre" -ForegroundColor Red
        Write-Host "   Ruta: $rutaCompleta" -ForegroundColor Gray
    }
    
    Write-Host ""
}

# Iniciar Microservicio de Catalogos
Iniciar-Microservicio -Nombre "Catalogos API" `
                       -Ruta "src\saludsa-catalogos-api\SaludSa.Catalogos.Api" `
                       -Puerto "7006 (HTTP) / 5006 (gRPC)" `
                       -Color "Green"

Start-Sleep -Seconds 2

# Iniciar Microservicio de Ventas
Iniciar-Microservicio -Nombre "Ventas API" `
                       -Ruta "src\saludsa-ventas-api\SaludSa.Ventas.Api" `
                       -Puerto "7008 (HTTP) / 5008 (HTTPS)" `
                       -Color "Magenta"

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "  ✅ Microservicios Iniciados              " -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "📡 Endpoints disponibles:" -ForegroundColor Yellow
Write-Host ""
Write-Host "   Catalogos:" -ForegroundColor Green
Write-Host "   • HTTP:    http://localhost:7006" -ForegroundColor Gray
Write-Host "   • Swagger: http://localhost:7006/swagger" -ForegroundColor Gray
Write-Host ""
Write-Host "   Ventas:" -ForegroundColor Magenta
Write-Host "   • HTTP:    http://localhost:7008" -ForegroundColor Gray
Write-Host "   • HTTPS:   https://localhost:5008" -ForegroundColor Gray
Write-Host "   • Swagger: https://localhost:5008/swagger" -ForegroundColor Gray
Write-Host ""
Write-Host "🧪 Para probar el endpoint de certificados:" -ForegroundColor Yellow
Write-Host "   POST http://localhost:7008/api/v1/certificado/generar" -ForegroundColor Cyan
Write-Host ""
Write-Host "📖 Ver guía de pruebas: docs\guia-pruebas-endpoint-certificado.md" -ForegroundColor Yellow
Write-Host ""
Write-Host "⚠️  Presiona Ctrl+C en cada ventana de PowerShell para detener los servicios" -ForegroundColor Red
Write-Host ""

