# Script para generar reporte de cobertura de Reportes
# Requiere: dotnet tool install -g dotnet-reportgenerator-globaltool

param(
    [switch]$Limpiar
)

$ErrorActionPreference = "Stop"

if ($Limpiar) {
    Write-Host "Limpiando TestResults anteriores..."
    if (Test-Path "TestResults") { Remove-Item -Recurse -Force TestResults }
}

Write-Host "Ejecutando tests con cobertura..."
dotnet test src/saludsa-reportes-api/SaludSa.Reportes.Api.sln --collect:"XPlat Code Coverage" --results-directory ./TestResults

if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

Write-Host "Restaurando herramientas locales (reportgenerator)..."
dotnet tool restore

Write-Host "Generando reporte HTML (fusionando Core + Infraestructura)..."
# IMPORTANTE: Cada proyecto de pruebas genera su propio coverage. Hay que fusionar ambos
# para que aparezca la cobertura de los CasosDeUso (proviene de Core.PruebasUnitarias)
$archivos = Get-ChildItem -Path TestResults -Filter coverage.cobertura.xml -Recurse
$ruta = ($archivos | ForEach-Object { $_.FullName }) -join ';'
dotnet reportgenerator "-reports:$ruta" "-targetdir:CoverageReport" "-reporttypes:Html"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Asegurate de ejecutar 'dotnet tool restore' desde la raiz del repo."
    exit $LASTEXITCODE
}

Write-Host "Reporte generado en CoverageReport/index.html"
