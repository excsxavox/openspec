# Script para ejecutar tests del microservicio Ventas con cobertura de código
# Incluye Core, Infraestructura y Api
#
# Uso (desde la raíz del repo api-nexsa):
#   .\scripts\ejecutar-tests-ventas.ps1
#   .\scripts\ejecutar-tests-ventas.ps1 -SkipBuild
#   .\scripts\ejecutar-tests-ventas.ps1 -Limpiar

param(
    [switch]$SkipBuild,
    [switch]$Limpiar
)

$Configuration = "Release"
$ResultsDirectory = "./TestResults"
$CoverletSettings = "coverlet.runsettings"

Write-Host "Ejecutando tests de Ventas..." -ForegroundColor Cyan
Write-Host ""

$testProjects = @(
    "tests/SaludSa.Compartido/SaludSa.Compartido.PruebasUnitarias.csproj",
    "tests/saludsa-ventas-api/SaludSa.Ventas.Core.PruebasUnitarias/SaludSa.Ventas.Core.PruebasUnitarias.csproj",
    "tests/saludsa-ventas-api/SaludSa.Ventas.Infraestructura.PruebasUnitarias/SaludSa.Ventas.Infraestructura.PruebasUnitarias.csproj",
    "tests/saludsa-ventas-api/SaludSa.Ventas.Api.PruebasUnitarias/SaludSa.Ventas.Api.PruebasUnitarias.csproj"
)

if ($Limpiar -and (Test-Path $ResultsDirectory)) {
    Write-Host "Limpiando TestResults anteriores..." -ForegroundColor Yellow
    Remove-Item -Path $ResultsDirectory -Recurse -Force
}

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Error ".NET SDK no esta instalado o no esta en el PATH"
    exit 1
}

if (-not (Test-Path $ResultsDirectory)) {
    New-Item -Path $ResultsDirectory -ItemType Directory | Out-Null
}

if (-not (Test-Path $CoverletSettings)) {
    Write-Warning "Archivo de configuracion de coverlet no encontrado: $CoverletSettings"
}

$successCount = 0
$failedProjects = @()

foreach ($project in $testProjects) {
    $projectName = Split-Path -Leaf (Split-Path -Parent $project)
    if (-not (Test-Path $project)) {
        Write-Warning "Proyecto no encontrado: $project (omitido)"
        continue
    }

    Write-Host "Ejecutando tests para: $projectName" -ForegroundColor Cyan
    $didBuild = $false
    try {
        if (-not $SkipBuild) {
            Write-Host "   Restaurando paquetes..." -ForegroundColor Yellow
            dotnet restore "$project"
            if ($LASTEXITCODE -ne 0) {
                Write-Error "   Error al restaurar: $project"
                $failedProjects += $projectName
                continue
            }
            Write-Host "   Compilando..." -ForegroundColor Yellow
            dotnet build "$project" -c $Configuration --no-restore
            if ($LASTEXITCODE -ne 0) {
                Write-Error "   Error al compilar: $project"
                $failedProjects += $projectName
                continue
            }
            $didBuild = $true
        }

        Write-Host "   Ejecutando tests con cobertura de codigo..." -ForegroundColor Yellow
        if (Test-Path $CoverletSettings) {
            $testParams = @(
                "-c", $Configuration,
                "--collect:`"XPlat Code Coverage`"",
                "--results-directory", $ResultsDirectory,
                "--settings", $CoverletSettings,
                "--logger", "trx;LogFileName=$projectName.trx",
                "--logger", "console;verbosity=normal"
            )
        } else {
            $testParams = @(
                "-c", $Configuration,
                "--collect:`"XPlat Code Coverage`"",
                "--results-directory", $ResultsDirectory,
                "--logger", "trx;LogFileName=$projectName.trx",
                "--logger", "console;verbosity=normal",
                "--", "DataCollectionRunSettings.DataCollectors.DataCollector.Configuration.Format=cobertura"
            )
        }
        if ($didBuild) { $testParams += "--no-build" }

        dotnet test "$project" @testParams

        if ($LASTEXITCODE -eq 0) {
            Write-Host "   Tests completados exitosamente para: $projectName" -ForegroundColor Green
            $successCount++
        } else {
            Write-Error "   Tests fallaron para: $projectName"
            $failedProjects += $projectName
        }
    } catch {
        Write-Error "   Error al ejecutar tests para $projectName : $($_.Exception.Message)"
        $failedProjects += $projectName
    }
    Write-Host ""
}

Write-Host "RESUMEN - Ventas" -ForegroundColor Cyan
Write-Host "   Exitosos: $successCount"
Write-Host "   Fallidos: $($failedProjects.Count)" -ForegroundColor $(if ($failedProjects.Count -gt 0) { "Red" } else { "Green" })

if ($failedProjects.Count -gt 0) {
    foreach ($failed in $failedProjects) {
        Write-Host "      - $failed" -ForegroundColor Red
    }
    exit 1
}

# Consolidar cobertura
$coverageFiles = Get-ChildItem -Path $ResultsDirectory -Filter "coverage.cobertura.xml" -Recurse -ErrorAction SilentlyContinue

if ($coverageFiles.Count -gt 0) {
    Write-Host ""
    Write-Host "Consolidando reportes de cobertura..." -ForegroundColor Yellow
    if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
        dotnet tool install --global dotnet-reportgenerator-globaltool
    }

    $rootPath = (Get-Location).Path.TrimEnd('\')
    $coveragePaths = ($coverageFiles | ForEach-Object { $_.FullName.Replace("$rootPath\", "") }) -join ";"
    $consolidatedCoverageDir = Join-Path $ResultsDirectory "consolidated"

    if (Test-Path $consolidatedCoverageDir) {
        Remove-Item -Path $consolidatedCoverageDir -Recurse -Force
    }
    New-Item -Path $consolidatedCoverageDir -ItemType Directory | Out-Null

    reportgenerator "-reports:$coveragePaths" "-targetdir:$consolidatedCoverageDir" "-reporttypes:Cobertura;Html" "-verbosity:Warning"

    if ($LASTEXITCODE -eq 0) {
        $consolidatedFile = Join-Path $consolidatedCoverageDir "Cobertura.xml"
        if (Test-Path $consolidatedFile) {
            $finalCoverageFile = Join-Path $ResultsDirectory "coverage.cobertura.xml"
            Copy-Item -Path $consolidatedFile -Destination $finalCoverageFile -Force
            Write-Host "Reporte consolidado: $finalCoverageFile" -ForegroundColor Green
        }
        $coverageReportDir = "CoverageReport"
        if (Test-Path $coverageReportDir) { Remove-Item -Path $coverageReportDir -Recurse -Force }
        Copy-Item -Path $consolidatedCoverageDir -Destination $coverageReportDir -Recurse -Force
        Write-Host "Reporte HTML: $coverageReportDir\index.html" -ForegroundColor Green
    }
}

Write-Host ""
Write-Host "Tests de Ventas completados" -ForegroundColor Green
exit 0
