# Script para extraer variables de los certificados HTML
# Busca todas las variables con @ en los HTMLs de certificados

$baseUrl = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api"
$username = "Affinity2"
$password = "ZZ&Uh+q8AK_dPU"

Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Extractor de Variables de Certificados" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host ""

# Deshabilitar validación de certificados SSL
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Autenticar
Write-Host "Autenticando en Affinity..." -ForegroundColor Yellow
$authBody = @{
    Username = $username
    Password = $password
} | ConvertTo-Json

try {
    $authResponse = Invoke-RestMethod -Uri "$baseUrl/user/authenticate" -Method Post -Body $authBody -ContentType "application/json" -SkipCertificateCheck
    $token = $authResponse.token
    Write-Host "  Token obtenido!" -ForegroundColor Green
} catch {
    Write-Host "  Error: $_" -ForegroundColor Red
    exit 1
}

# Consultar algunos certificados para obtener los HTMLs
Write-Host "Consultando certificados de muestra..." -ForegroundColor Yellow

$headers = @{
    Authorization = "Bearer $token"
}

$variablesEncontradas = @{}
$htmlsAnalizados = 0

# Probar con diferentes combinaciones para capturar todas las variables posibles
$muestras = @(
    @{client_type_id=1; plan_id=169; payment_type_id=1},
    @{client_type_id=1; plan_id=169; payment_type_id=2},
    @{client_type_id=2; plan_id=169; payment_type_id=1},
    @{client_type_id=2; plan_id=169; payment_type_id=2},
    @{client_type_id=1; plan_id=174; payment_type_id=1},
    @{client_type_id=2; plan_id=188; payment_type_id=2}
)

foreach ($muestra in $muestras) {
    try {
        $url = "$baseUrl/sales/certificate?client_type_id=$($muestra.client_type_id)&plan_id=$($muestra.plan_id)&payment_type_id=$($muestra.payment_type_id)"
        $response = Invoke-RestMethod -Uri $url -Method Get -Headers $headers -SkipCertificateCheck
        
        if ($response.status -and $response.data.certificateHtml) {
            $html = $response.data.certificateHtml
            $htmlsAnalizados++
            
            # Buscar todas las variables con @ seguido de palabra
            $matches = [regex]::Matches($html, '@\w+')
            
            foreach ($match in $matches) {
                $variable = $match.Value
                if (-not $variablesEncontradas.ContainsKey($variable)) {
                    $variablesEncontradas[$variable] = @{
                        Count = 0
                        Contextos = @()
                    }
                }
                $variablesEncontradas[$variable].Count++
                
                # Extraer contexto (50 caracteres antes y después)
                $inicio = [Math]::Max(0, $match.Index - 50)
                $longitud = [Math]::Min(100, $html.Length - $inicio)
                $contexto = $html.Substring($inicio, $longitud).Trim()
                
                if ($variablesEncontradas[$variable].Contextos.Count -lt 3) {
                    $variablesEncontradas[$variable].Contextos += $contexto
                }
            }
        }
    } catch {
        Write-Host "  Advertencia: Error en muestra - $_" -ForegroundColor Yellow
    }
}

Write-Host "  HTMLs analizados: $htmlsAnalizados" -ForegroundColor Green
Write-Host "  Variables encontradas: $($variablesEncontradas.Count)" -ForegroundColor Green
Write-Host ""

# Guardar resultados
Write-Host "Generando reporte..." -ForegroundColor Yellow

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$archivoVariables = "variables-certificados-$timestamp.txt"

$contenido = @"
=================================================================
VARIABLES DE CERTIFICADOS DE AFFINITY
=================================================================
Fecha: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

RESUMEN:
-----------------------------------------------------------------
HTMLs analizados: $htmlsAnalizados
Total de variables encontradas: $($variablesEncontradas.Count)

LISTADO DE VARIABLES:
=================================================================

"@

# Ordenar variables alfabéticamente
$variablesOrdenadas = $variablesEncontradas.GetEnumerator() | Sort-Object Name

foreach ($variable in $variablesOrdenadas) {
    $contenido += @"
Variable: $($variable.Name)
Apariciones: $($variable.Value.Count)
Contextos de uso:
"@
    
    foreach ($contexto in $variable.Value.Contextos) {
        $contexto = $contexto -replace "`r`n", " " -replace "`n", " "
        $contenido += @"
  - ...$contexto...

"@
    }
    
    $contenido += "`n"
}

$contenido += @"
=================================================================
FIN DEL REPORTE
=================================================================

FORMATO DE LAS VARIABLES:
-----------------------------------------------------------------
Las variables utilizan el formato: @NombreVariable

Ejemplos típicos en templates Razor/HTML:
- @Model.NombreCliente
- @DateTime.Now
- @item.Valor
- @variable

NOTAS:
-----------------------------------------------------------------
1. Estas variables deben ser reemplazadas en el backend antes de
   enviar el HTML al frontend
2. Algunas pueden ser expresiones de Razor más complejas
3. El contexto muestra cómo se usa cada variable en el HTML

"@

$contenido | Out-File -FilePath $archivoVariables -Encoding UTF8

Write-Host "  Archivo generado: $archivoVariables" -ForegroundColor Green
Write-Host ""

# Mostrar resumen
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "RESUMEN" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan
Write-Host "Variables encontradas: $($variablesEncontradas.Count)" -ForegroundColor White
Write-Host ""
Write-Host "TOP 10 VARIABLES MAS USADAS:" -ForegroundColor Yellow
$top10 = $variablesOrdenadas | Sort-Object {$_.Value.Count} -Descending | Select-Object -First 10
foreach ($var in $top10) {
    Write-Host "  $($var.Name): $($var.Value.Count) veces" -ForegroundColor White
}
Write-Host ""
Write-Host "Archivo generado: $archivoVariables" -ForegroundColor Cyan
Write-Host "==================================================" -ForegroundColor Cyan

