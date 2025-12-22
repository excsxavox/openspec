#!/bin/bash

# Script para iniciar ambos microservicios (Catalogos y Ventas)
# Uso: ./scripts/iniciar-microservicios.sh

echo "============================================"
echo "  Iniciando Microservicios - SaludSa API  "
echo "============================================"
echo ""

# Obtener la ruta raíz del proyecto
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(dirname "$SCRIPT_DIR")"

echo "📂 Directorio del proyecto: $PROJECT_ROOT"
echo ""

# Función para iniciar un microservicio en una nueva terminal
function iniciar_microservicio() {
    local nombre=$1
    local ruta=$2
    local puerto=$3
    
    local ruta_completa="$PROJECT_ROOT/$ruta"
    
    if [ -d "$ruta_completa" ]; then
        echo "✅ Iniciando $nombre en puerto $puerto..."
        
        # Detectar el terminal disponible
        if command -v gnome-terminal &> /dev/null; then
            gnome-terminal -- bash -c "cd '$ruta_completa' && echo '🚀 $nombre' && echo 'Puerto: $puerto' && echo '' && dotnet run; exec bash"
        elif command -v xterm &> /dev/null; then
            xterm -e "cd '$ruta_completa' && echo '🚀 $nombre' && echo 'Puerto: $puerto' && echo '' && dotnet run; bash" &
        elif command -v konsole &> /dev/null; then
            konsole -e "cd '$ruta_completa' && echo '🚀 $nombre' && echo 'Puerto: $puerto' && echo '' && dotnet run; bash" &
        else
            echo "   ⚠️  No se pudo detectar un terminal. Ejecuta manualmente:"
            echo "      cd $ruta_completa && dotnet run"
        fi
        
        echo "   → Terminal abierto para $nombre"
    else
        echo "❌ Error: No se encontró el directorio de $nombre"
        echo "   Ruta: $ruta_completa"
    fi
    
    echo ""
}

# Iniciar Microservicio de Catalogos
iniciar_microservicio "Catalogos API" \
                       "src/saludsa-catalogos-api/SaludSa.Catalogos.Api" \
                       "7006 (HTTP) / 5006 (gRPC)"

sleep 2

# Iniciar Microservicio de Ventas
iniciar_microservicio "Ventas API" \
                       "src/saludsa-ventas-api/SaludSa.Ventas.Api" \
                       "7008 (HTTP) / 5008 (HTTPS)"

echo "============================================"
echo "  ✅ Microservicios Iniciados              "
echo "============================================"
echo ""
echo "📡 Endpoints disponibles:"
echo ""
echo "   Catalogos:"
echo "   • HTTP:    http://localhost:7006"
echo "   • Swagger: http://localhost:7006/swagger"
echo ""
echo "   Ventas:"
echo "   • HTTP:    http://localhost:7008"
echo "   • HTTPS:   https://localhost:5008"
echo "   • Swagger: https://localhost:5008/swagger"
echo ""
echo "🧪 Para probar el endpoint de certificados:"
echo "   POST http://localhost:7008/api/v1/certificado/generar"
echo ""
echo "📖 Ver guía de pruebas: docs/guia-pruebas-endpoint-certificado.md"
echo ""
echo "⚠️  Presiona Ctrl+C en cada terminal para detener los servicios"
echo ""

