# ============================================================================
# Script para agregar Affinity BaseUrl al Key Vault
# ============================================================================

Write-Host "Configurando Affinity--BaseUrl en Key Vault..." -ForegroundColor Cyan

# Nombre del Key Vault (ajusta si es diferente)
$keyVaultName = "kv-saludsa-dev"  # O kv-nexsa-dev

# URL de Affinity
$affinityBaseUrl = "https://servialamodedesarrollo.southcentralus.cloudapp.azure.com:7007"

try {
    # Agregar el secreto al Key Vault
    az keyvault secret set `
        --vault-name $keyVaultName `
        --name "Affinity--BaseUrl" `
        --value $affinityBaseUrl

    Write-Host "✅ Secreto 'Affinity--BaseUrl' configurado exitosamente" -ForegroundColor Green
    
    # Verificar que se creó correctamente
    Write-Host "`nVerificando secretos de Affinity en Key Vault..." -ForegroundColor Yellow
    az keyvault secret list `
        --vault-name $keyVaultName `
        --query "[?starts_with(name, 'Affinity')].{Name:name, Enabled:attributes.enabled}" `
        --output table
}
catch {
    Write-Host "❌ Error al configurar el secreto: $_" -ForegroundColor Red
    Write-Host "   Asegúrate de estar autenticado con: az login" -ForegroundColor Yellow
    exit 1
}

Write-Host "`n✅ Configuración completada. Reinicia el microservicio de Ventas para que tome el nuevo valor." -ForegroundColor Green

