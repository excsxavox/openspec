# Script para CARGAR todos los certificados de Affinity EN REDIS
# Consulta los 692 certificados y los guarda en Redis

$baseUrl = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api"
$username = "Affinity2"
$password = "ZZ&Uh+q8AK_dPU"

Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "  CARGANDO CERTIFICADOS DE AFFINITY EN REDIS" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host ""

# Deshabilitar validación de certificados SSL
if (-not ([System.Management.Automation.PSTypeName]'ServerCertificateValidationCallback').Type)
{
    $certCallback = @"
    using System;
    using System.Net;
    using System.Net.Security;
    using System.Security.Cryptography.X509Certificates;
    public class ServerCertificateValidationCallback
    {
        public static void Ignore()
        {
            if(ServicePointManager.ServerCertificateValidationCallback ==null)
            {
                ServicePointManager.ServerCertificateValidationCallback += 
                    delegate
                    (
                        Object obj, 
                        X509Certificate certificate, 
                        X509Chain chain, 
                        SslPolicyErrors errors
                    )
                    {
                        return true;
                    };
            }
        }
    }
"@
    Add-Type $certCallback
}
[ServerCertificateValidationCallback]::Ignore()
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Paso 1: Autenticar
Write-Host "Paso 1: Autenticando en Affinity..." -ForegroundColor Yellow
$authBody = @{
    Username = $username
    Password = $password
} | ConvertTo-Json

try {
    $authResponse = Invoke-RestMethod -Uri "$baseUrl/user/authenticate" -Method Post -Body $authBody -ContentType "application/json"
    $token = $authResponse.token
    Write-Host "  ✅ Token obtenido" -ForegroundColor Green
    Write-Host ""
} catch {
    Write-Host "  ❌ Error al autenticar: $_" -ForegroundColor Red
    exit 1
}

$headers = @{
    Authorization = "Bearer $token"
}

# Paso 2: Obtener planes
Write-Host "Paso 2: Obteniendo planes activos..." -ForegroundColor Yellow
try {
    $empresasResponse = Invoke-RestMethod -Uri "$baseUrl/companies" -Method Get -Headers $headers
    $empresasActivas = $empresasResponse.data | Where-Object { $_.classification_id -eq 4 -and $_.status -eq "ACTIVO" }
    
    Write-Host "  Empresas activas: $($empresasActivas.Count)" -ForegroundColor White
    
    $planesUnicos = @()
    $planIds = @{}  # Para tracking de IDs únicos
    
    foreach ($empresa in $empresasActivas) {
        try {
            Write-Host "  Consultando planes de empresa ID: $($empresa.id)..." -ForegroundColor Gray
            $planesResponse = Invoke-RestMethod -Uri "$baseUrl/planProduct/all?sponsor_id=$($empresa.id)" -Method Get -Headers $headers -TimeoutSec 10
            if ($planesResponse.status -and $planesResponse.data) {
                foreach ($plan in $planesResponse.data) {
                    if (-not $planIds.ContainsKey($plan.plan_id)) {
                        $planIds[$plan.plan_id] = $true
                        $planesUnicos += $plan
                    }
                }
            }
        } catch {
            Write-Host "  Advertencia: Error al obtener planes de empresa $($empresa.id)" -ForegroundColor Yellow
        }
    }
    
    Write-Host "  ✅ Planes unicos encontrados: $($planesUnicos.Count)" -ForegroundColor Green
    Write-Host ""
    
    if ($planesUnicos.Count -eq 0) {
        Write-Host "  ❌ No se encontraron planes. Abortando." -ForegroundColor Red
        exit 1
    }
} catch {
    Write-Host "  ❌ Error al obtener empresas: $_" -ForegroundColor Red
    exit 1
}

# Paso 3: Calcular combinaciones
$clientTypes = @(1, 2)  # TITULAR, TERCERO
$paymentTypes = @(1, 2) # AHORROS, CORRIENTE

$totalCombinaciones = $clientTypes.Count * $planesUnicos.Count * $paymentTypes.Count
Write-Host "Paso 3: Calculando combinaciones..." -ForegroundColor Yellow
Write-Host "  - Tipos de cliente: $($clientTypes.Count) (TITULAR=1, TERCERO=2)" -ForegroundColor White
Write-Host "  - Planes: $($planesUnicos.Count)" -ForegroundColor White
Write-Host "  - Tipos de pago: $($paymentTypes.Count) (AHORROS=1, CORRIENTE=2)" -ForegroundColor White
Write-Host "  📊 TOTAL COMBINACIONES: $totalCombinaciones" -ForegroundColor Cyan
Write-Host ""

# Paso 4: Cargar certificados en Redis
Write-Host "Paso 4: Cargando certificados en Redis..." -ForegroundColor Yellow
Write-Host "  ⏱️  Esto tardará ~5-10 minutos" -ForegroundColor Yellow
Write-Host ""

$contador = 0
$exitosos = 0
$errores = 0
$ttlSegundos = 90000  # 25 horas en segundos

foreach ($clientType in $clientTypes) {
    foreach ($plan in $planesUnicos) {
        foreach ($paymentType in $paymentTypes) {
            $contador++
            $porcentaje = [math]::Round(($contador / $totalCombinaciones) * 100, 1)
            
            Write-Progress -Activity "Cargando certificados en Redis" -Status "$contador de $totalCombinaciones ($porcentaje%)" -PercentComplete $porcentaje
            
            try {
                # Consultar Affinity
                $url = "$baseUrl/sales/certificate?client_type_id=$clientType&plan_id=$($plan.plan_id)&payment_type_id=$paymentType"
                $response = Invoke-RestMethod -Uri $url -Method Get -Headers $headers -TimeoutSec 10
                
                if ($response.status) {
                    # Construir clave de Redis
                    $redisKey = "affinity:catalogos:certificado:client_type_id=$clientType&plan_id=$($plan.plan_id)&payment_type_id=$paymentType"
                    
                    # Convertir respuesta a JSON
                    $jsonData = $response | ConvertTo-Json -Depth 10 -Compress
                    
                    # Guardar en Redis con TTL de 25 horas
                    $escapedJson = $jsonData -replace '"', '\"'
                    memurai-cli SET $redisKey $jsonData EX $ttlSegundos | Out-Null
                    
                    $exitosos++
                    
                    # Log cada 50 items
                    if ($contador % 50 -eq 0) {
                        Write-Host "  ✅ Progreso: $contador/$totalCombinaciones ($exitosos exitosos, $errores errores)" -ForegroundColor Green
                    }
                } else {
                    $errores++
                    $msg = $response.message
                    Write-Host "  Error en certificado $contador : $msg" -ForegroundColor Yellow
                }
            } catch {
                $errores++
                if ($errores % 10 -eq 0) {
                    Write-Host "  Error en request $contador" -ForegroundColor Yellow
                }
            }
            
            # Pequeña pausa para no saturar
            Start-Sleep -Milliseconds 100
        }
    }
}

Write-Progress -Activity "Cargando certificados en Redis" -Completed

Write-Host ""
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "  RESUMEN FINAL" -ForegroundColor Cyan
Write-Host "==================================================================" -ForegroundColor Cyan
Write-Host "Total combinaciones procesadas: $contador" -ForegroundColor White
Write-Host "✅ Exitosos cargados en Redis: $exitosos" -ForegroundColor Green
Write-Host "❌ Errores: $errores" -ForegroundColor Red
Write-Host ""
Write-Host "📦 Los certificados están en Redis con clave:" -ForegroundColor Cyan
Write-Host "   affinity:catalogos:certificado:client_type_id=X&plan_id=Y&payment_type_id=Z" -ForegroundColor White
Write-Host ""
Write-Host "🕒 TTL: 25 horas" -ForegroundColor Cyan
Write-Host ""
Write-Host "✅ ¡LISTO! Los certificados están cargados en Redis" -ForegroundColor Green
Write-Host "==================================================================" -ForegroundColor Cyan

