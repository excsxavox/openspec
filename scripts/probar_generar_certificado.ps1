# =============================================================================
# Script para probar el endpoint de generación de certificados
# Uso:
#   1. Ejecutar listar_ventas_para_certificado.sql para obtener un IdVentas válido
#   2. Ejecutar este script con el IdVentas como parámetro
#
# Ejemplos:
#   .\probar_generar_certificado.ps1
#   .\probar_generar_certificado.ps1 -IdVentas "3fa85f64-5717-4562-b3fc-2c963f66afa6"
#   .\probar_generar_certificado.ps1 -BaseUrl "http://127.0.0.1:7008"
# =============================================================================

param(
    [Parameter()]
    [string]$IdVentas = "",
    [string]$BaseUrl = "http://127.0.0.1:7008",
    [string]$Token = ""
)

$endpoint = "$BaseUrl/api/ventas/v1/certificado/generar"
$body = @{ idVentas = $IdVentas } | ConvertTo-Json

Write-Host "Endpoint: $endpoint" -ForegroundColor Cyan
Write-Host "Body: $body" -ForegroundColor Gray

if ([string]::IsNullOrWhiteSpace($IdVentas)) {
    Write-Host "`nERROR: Debe proporcionar un IdVentas válido." -ForegroundColor Red
    Write-Host "Ejecute el script SQL listar_ventas_para_certificado.sql para obtener ventas disponibles." -ForegroundColor Yellow
    Write-Host "`nUso: .\probar_generar_certificado.ps1 -IdVentas `"<guid-de-venta>`"" -ForegroundColor Yellow
    exit 1
}

$headers = @{
    "Content-Type" = "application/json"
}

if (-not [string]::IsNullOrWhiteSpace($Token)) {
    $headers["Authorization"] = "Bearer $Token"
}

try {
    $response = Invoke-WebRequest -Uri $endpoint -Method POST -Body $body -Headers $headers -UseBasicParsing

    Write-Host "`nStatus: $($response.StatusCode)" -ForegroundColor Green

    $contentType = $response.Headers["Content-Type"]
    if ($contentType -like "*application/pdf*") {
        $outputFile = "certificado_$IdVentas.pdf"
        [System.IO.File]::WriteAllBytes($outputFile, $response.Content)
        Write-Host "PDF guardado en: $outputFile" -ForegroundColor Green
    } else {
        $jsonResponse = $response.Content | ConvertFrom-Json
        Write-Host "`nRespuesta:" -ForegroundColor Green
        $jsonResponse | ConvertTo-Json -Depth 5 | Write-Host
    }
}
catch {
    Write-Host "`nError: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $reader.BaseStream.Position = 0
        $reader.DiscardBufferedData()
        $errorBody = $reader.ReadToEnd()
        Write-Host "Detalle: $errorBody" -ForegroundColor Red
    }
    exit 1
}
