# Script para consultar todos los certificados posibles de Affinity
# NO modifica el proyecto, solo hace consultas y guarda resultados

$baseUrl = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api"
$username = "Affinity2"
$password = "ZZ&Uh+q8AK_dPU"

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Analizador de Certificados de Affinity" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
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
    Write-Host "  Token obtenido exitosamente!" -ForegroundColor Green
    Write-Host ""
} catch {
    Write-Host "  Error al autenticar: $_" -ForegroundColor Red
    exit 1
}

# Paso 2: Obtener empresas para sacar planes
Write-Host "Paso 2: Obteniendo empresas activas..." -ForegroundColor Yellow
$headers = @{
    Authorization = "Bearer $token"
}

try {
    $empresasResponse = Invoke-RestMethod -Uri "$baseUrl/companies" -Method Get -Headers $headers
    $empresasActivas = $empresasResponse.data | Where-Object { $_.classification_id -eq 4 -and $_.status -eq "ACTIVO" }
    Write-Host "  Empresas activas encontradas: $($empresasActivas.Count)" -ForegroundColor Green
    Write-Host ""
} catch {
    Write-Host "  Error al obtener empresas: $_" -ForegroundColor Red
    exit 1
}

# Paso 3: Obtener todos los planes
Write-Host "Paso 3: Obteniendo todos los planes..." -ForegroundColor Yellow
$todosLosPlanes = @()

foreach ($empresa in $empresasActivas) {
    try {
        $planesResponse = Invoke-RestMethod -Uri "$baseUrl/planProduct/all?sponsor_id=$($empresa.id)" -Method Get -Headers $headers
        if ($planesResponse.status -and $planesResponse.data) {
            foreach ($plan in $planesResponse.data) {
                $todosLosPlanes += $plan
            }
        }
    } catch {
        Write-Host "  Advertencia: Error al obtener planes de empresa $($empresa.id)" -ForegroundColor Yellow
    }
}

$planesUnicos = $todosLosPlanes | Select-Object -Property plan_id -Unique
Write-Host "  Total de planes unicos encontrados: $($planesUnicos.Count)" -ForegroundColor Green
Write-Host ""

# Paso 4: Definir combinaciones
$clientTypes = @(1, 2)  # TITULAR, TERCERO
$paymentTypes = @(1, 2) # AHORROS, CORRIENTE

$totalCombinaciones = $clientTypes.Count * $planesUnicos.Count * $paymentTypes.Count
Write-Host "Paso 4: Calculando combinaciones..." -ForegroundColor Yellow
Write-Host "  - Tipos de cliente: $($clientTypes.Count) (TITULAR=1, TERCERO=2)" -ForegroundColor White
Write-Host "  - Planes: $($planesUnicos.Count)" -ForegroundColor White
Write-Host "  - Tipos de pago: $($paymentTypes.Count) (AHORROS=1, CORRIENTE=2)" -ForegroundColor White
Write-Host "  TOTAL COMBINACIONES: $totalCombinaciones" -ForegroundColor Cyan
Write-Host ""

# Paso 5: Consultar todos los certificados
Write-Host "Paso 5: Consultando certificados..." -ForegroundColor Yellow
Write-Host "  Esto puede tardar varios minutos..." -ForegroundColor Yellow
Write-Host ""

$resultados = @()
$contador = 0
$exitosos = 0
$errores = 0

foreach ($clientType in $clientTypes) {
    foreach ($plan in $planesUnicos) {
        foreach ($paymentType in $paymentTypes) {
            $contador++
            $porcentaje = [math]::Round(($contador / $totalCombinaciones) * 100, 1)
            
            Write-Progress -Activity "Consultando certificados" -Status "$contador de $totalCombinaciones ($porcentaje%)" -PercentComplete $porcentaje
            
            try {
                $url = "$baseUrl/sales/certificate?client_type_id=$clientType&plan_id=$($plan.plan_id)&payment_type_id=$paymentType"
                $response = Invoke-RestMethod -Uri $url -Method Get -Headers $headers -TimeoutSec 10
                
                if ($response.status) {
                    $exitosos++
                    $resultado = [PSCustomObject]@{
                        Combinacion = "$contador"
                        ClientTypeId = $clientType
                        ClientType = if ($clientType -eq 1) { "TITULAR" } else { "TERCERO" }
                        PlanId = $plan.plan_id
                        PaymentTypeId = $paymentType
                        PaymentType = if ($paymentType -eq 1) { "AHORROS" } else { "CORRIENTE" }
                        Estado = "EXITOSO"
                        TamanoHtml = if ($response.data.certificateHtml) { $response.data.certificateHtml.Length } else { 0 }
                        Mensaje = "OK"
                    }
                    $resultados += $resultado
                } else {
                    $errores++
                }
            } catch {
                $errores++
                $resultado = [PSCustomObject]@{
                    Combinacion = "$contador"
                    ClientTypeId = $clientType
                    ClientType = if ($clientType -eq 1) { "TITULAR" } else { "TERCERO" }
                    PlanId = $plan.plan_id
                    PaymentTypeId = $paymentType
                    PaymentType = if ($paymentType -eq 1) { "AHORROS" } else { "CORRIENTE" }
                    Estado = "ERROR"
                    TamanoHtml = 0
                    Mensaje = $_.Exception.Message
                }
                $resultados += $resultado
            }
            
            # Pequeña pausa para no saturar Affinity
            Start-Sleep -Milliseconds 100
        }
    }
}

Write-Progress -Activity "Consultando certificados" -Completed

# Paso 6: Guardar resultados
Write-Host ""
Write-Host "Paso 6: Guardando resultados..." -ForegroundColor Yellow

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$archivoResultados = "analisis-certificados-$timestamp.txt"

$contenido = @"
=================================================================
ANALISIS DE CERTIFICADOS DE AFFINITY
=================================================================
Fecha: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

RESUMEN:
-----------------------------------------------------------------
Total de combinaciones probadas: $totalCombinaciones
Exitosas: $exitosos ($([math]::Round(($exitosos/$totalCombinaciones)*100, 1))%)
Errores: $errores ($([math]::Round(($errores/$totalCombinaciones)*100, 1))%)

COMBINACIONES:
-----------------------------------------------------------------
- Tipos de cliente: $($clientTypes.Count) (TITULAR=1, TERCERO=2)
- Planes unicos: $($planesUnicos.Count)
- Tipos de pago: $($paymentTypes.Count) (AHORROS=1, CORRIENTE=2)

RESULTADOS DETALLADOS:
=================================================================

"@

foreach ($resultado in $resultados) {
    $contenido += @"
[$($resultado.Combinacion)] $($resultado.Estado)
  - Cliente: $($resultado.ClientType) (ID: $($resultado.ClientTypeId))
  - Plan ID: $($resultado.PlanId)
  - Pago: $($resultado.PaymentType) (ID: $($resultado.PaymentTypeId))
  - Tamaño HTML: $($resultado.TamanoHtml) bytes
  - Mensaje: $($resultado.Mensaje)

"@
}

$contenido += @"
=================================================================
FIN DEL ANALISIS
=================================================================

CONCLUSIONES:
-----------------------------------------------------------------
1. Tiempo estimado de precarga: $([math]::Round($totalCombinaciones * 0.3, 1)) segundos (~$([math]::Round(($totalCombinaciones * 0.3) / 60, 1)) minutos)
2. Llamadas a Affinity: $totalCombinaciones
3. Espacio estimado en Redis: $([math]::Round(($exitosos * 5) / 1024, 2)) MB (asumiendo ~5KB por certificado)
4. Tasa de éxito: $([math]::Round(($exitosos/$totalCombinaciones)*100, 1))%

RECOMENDACION:
-----------------------------------------------------------------
"@

if ($totalCombinaciones -lt 50) {
    $contenido += "Precargar TODOS los certificados (pocas combinaciones)`n"
} elseif ($totalCombinaciones -lt 200) {
    $contenido += "Considerar precarga HIBRIDA (combinaciones más usadas)`n"
} else {
    $contenido += "Mantener ON-DEMAND (demasiadas combinaciones)`n"
}

$contenido | Out-File -FilePath $archivoResultados -Encoding UTF8

Write-Host "  Resultados guardados en: $archivoResultados" -ForegroundColor Green
Write-Host ""

# Mostrar resumen
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "RESUMEN FINAL" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Total combinaciones: $totalCombinaciones" -ForegroundColor White
Write-Host "Exitosas: $exitosos" -ForegroundColor Green
Write-Host "Errores: $errores" -ForegroundColor Red
Write-Host "Tiempo estimado precarga: $([math]::Round($totalCombinaciones * 0.3, 1))s (~$([math]::Round(($totalCombinaciones * 0.3) / 60, 1)) min)" -ForegroundColor Yellow
Write-Host "Archivo generado: $archivoResultados" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan

