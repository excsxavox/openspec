# Script para extraer el HTML completo de un certificado

$baseUrl = "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api"
$username = "Affinity2"
$password = "ZZ&Uh+q8AK_dPU"

Write-Host "Consultando certificado..." -ForegroundColor Yellow

[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

# Autenticar
$authBody = @{
    Username = $username
    Password = $password
} | ConvertTo-Json

$authResponse = Invoke-RestMethod -Uri "$baseUrl/user/authenticate" -Method Post -Body $authBody -ContentType "application/json" -SkipCertificateCheck
$token = $authResponse.token

# Consultar certificado
$headers = @{
    Authorization = "Bearer $token"
}

$url = "$baseUrl/sales/certificate?client_type_id=1&plan_id=3&payment_type_id=1"

try {
    # Obtener respuesta raw como texto
    $response = Invoke-WebRequest -Uri $url -Method Get -Headers $headers -SkipCertificateCheck
    $responseText = $response.Content
    
    Write-Host "Respuesta obtenida (longitud: $($responseText.Length) caracteres)" -ForegroundColor Green
    
    # Guardar respuesta completa
    $timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
    $archivoRaw = "certificado-raw-$timestamp.txt"
    $responseText | Out-File -FilePath $archivoRaw -Encoding UTF8
    Write-Host "Respuesta guardada en: $archivoRaw" -ForegroundColor Cyan
    
    # Parsear JSON
    $json = $responseText | ConvertFrom-Json
    
    # Buscar el HTML en diferentes posibles campos
    $htmlContent = $null
    
    if ($json.data.html_content) {
        if ($json.data.html_content -is [array] -and $json.data.html_content.Count -gt 0) {
            $htmlContent = $json.data.html_content -join "`n"
        } elseif ($json.data.html_content -is [string]) {
            $htmlContent = $json.data.html_content
        }
    }
    
    if ($json.data.certificateHtml) {
        $htmlContent = $json.data.certificateHtml
    }
    
    if ($json.data.content) {
        $htmlContent = $json.data.content
    }
    
    if ($htmlContent) {
        Write-Host "HTML encontrado (longitud: $($htmlContent.Length) caracteres)" -ForegroundColor Green
        
        # Guardar HTML
        $archivoHtml = "certificado-html-$timestamp.html"
        $htmlContent | Out-File -FilePath $archivoHtml -Encoding UTF8
        Write-Host "HTML guardado en: $archivoHtml" -ForegroundColor Cyan
        
        # Buscar variables con @
        Write-Host "`nBuscando variables con @..." -ForegroundColor Yellow
        
        $variablesEncontradas = @{}
        
        # Patrón para capturar variables: @ seguido de palabra o expresión
        $patrones = @(
            '@\w+(?:\.\w+)*',           # @variable o @Model.Propiedad
            '@\{[^}]+\}',                # @{expresion}
            '@\([^)]+\)',                # @(expresion)
            '@foreach[^{]+\{',           # @foreach
            '@if[^{]+\{',                # @if
            '@\*[^*]+\*@'                # @* comentarios *@
        )
        
        foreach ($patron in $patrones) {
            $matches = [regex]::Matches($htmlContent, $patron)
            
            foreach ($match in $matches) {
                $variable = $match.Value
                if (-not $variablesEncontradas.ContainsKey($variable)) {
                    $variablesEncontradas[$variable] = @{
                        Count = 0
                        Contextos = @()
                    }
                }
                $variablesEncontradas[$variable].Count++
                
                # Extraer contexto
                $inicio = [Math]::Max(0, $match.Index - 80)
                $longitud = [Math]::Min(160, $htmlContent.Length - $inicio)
                $contexto = $htmlContent.Substring($inicio, $longitud).Trim()
                
                if ($variablesEncontradas[$variable].Contextos.Count -lt 2) {
                    $variablesEncontradas[$variable].Contextos += $contexto
                }
            }
        }
        
        # Guardar reporte de variables
        $archivoVariables = "variables-certificado-$timestamp.txt"
        
        $contenido = @"
=================================================================
VARIABLES ENCONTRADAS EN CERTIFICADO
=================================================================
Fecha: $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")
Archivo HTML: $archivoHtml

Total de variables encontradas: $($variablesEncontradas.Count)

=================================================================
LISTADO DE VARIABLES
=================================================================

"@
        
        $variablesOrdenadas = $variablesEncontradas.GetEnumerator() | Sort-Object {$_.Value.Count} -Descending
        
        foreach ($variable in $variablesOrdenadas) {
            $contenido += @"

Variable: $($variable.Name)
Apariciones: $($variable.Value.Count) veces

Contextos de uso:
"@
            foreach ($contexto in $variable.Value.Contextos) {
                $contextoLimpio = $contexto -replace "`r`n", " " -replace "`n", " " -replace "\s+", " "
                $contenido += @"

  [...$contextoLimpio...]

"@
            }
        }
        
        $contenido += @"

=================================================================
RESUMEN
=================================================================
Total variables únicas: $($variablesEncontradas.Count)
Total apariciones: $(($variablesEncontradas.Values | Measure-Object -Property Count -Sum).Sum)

Top 10 más usadas:
"@
        
        $top10 = $variablesOrdenadas | Select-Object -First 10
        foreach ($var in $top10) {
            $contenido += "`n  $($var.Value.Count)x - $($var.Name)"
        }
        
        $contenido | Out-File -FilePath $archivoVariables -Encoding UTF8
        
        Write-Host "`nVariables encontradas: $($variablesEncontradas.Count)" -ForegroundColor Green
        Write-Host "Reporte guardado en: $archivoVariables" -ForegroundColor Cyan
        
        # Mostrar top 10
        Write-Host "`nTop 10 variables más usadas:" -ForegroundColor Yellow
        foreach ($var in $top10) {
            Write-Host "  $($var.Value.Count)x - $($var.Name)" -ForegroundColor White
        }
        
    } else {
        Write-Host "No se encontró contenido HTML en la respuesta" -ForegroundColor Red
        Write-Host "Campos disponibles en data:" -ForegroundColor Yellow
        $json.data.PSObject.Properties | ForEach-Object {
            Write-Host "  - $($_.Name): $($_.Value.GetType().Name)" -ForegroundColor White
        }
    }
    
} catch {
    Write-Host "Error: $_" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
}

