#!/bin/bash
# Script para aplicar migraciones de Ventas y Clientes
# Uso: ./scripts/aplicar-migraciones.sh

echo "==========================================="
echo "Aplicando migraciones a la base de datos"
echo "==========================================="
echo ""

# 1. Migración del esquema Ventas
echo "1. Aplicando migración del esquema Ventas..."
cd src/saludsa-ventas-api
dotnet ef database update --project SaludSa.Ventas.Infraestructura --startup-project SaludSa.Ventas.Api --context VentasDbContext

if [ $? -ne 0 ]; then
    echo "ERROR: Falló la migración de Ventas"
    cd ../..
    exit 1
fi

echo "✓ Migración de Ventas aplicada correctamente"
echo ""

# Volver a la raíz
cd ../..

# 2. Migración del esquema Clientes
echo "2. Aplicando migración del esquema Clientes..."
cd src/saludsa-clientes-api
dotnet ef database update --project SaludSa.Clientes.Infraestructura --startup-project SaludSa.Clientes.Api --context ClientesDbContext

if [ $? -ne 0 ]; then
    echo "ERROR: Falló la migración de Clientes"
    cd ../..
    exit 1
fi

echo "✓ Migración de Clientes aplicada correctamente"
echo ""

# Volver a la raíz
cd ../..

echo "==========================================="
echo "✓ Todas las migraciones aplicadas exitosamente"
echo "==========================================="
