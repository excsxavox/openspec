# Script para ejecutar todos los tests de todos los microservicios con cobertura de código
# Versión para Azure DevOps y ejecución local

param(
    [switch]$SkipBuild,
    [switch]$Limpiar
)

$Configuration = "Release"
$ResultsDirectory = "./TestResults"
$CoverletSettings = "coverlet.runsettings"

Write-Host "Ejecutando tests de todos los microservicios..." -ForegroundColor Cyan
Write-Host ""

# Usar proyectos de prueba directamente en lugar de soluciones
# Incluye Core, Infraestructura y Api para cobertura completa en SonarQube
# Omitido: SaludSa.Perfil.Api (ListarPerfilesCasoDeUso es clase concreta, no mockeable)
$testProjects = @(
    "tests/SaludSa.Compartido/SaludSa.Compartido.PruebasUnitarias.csproj",
    "tests/saludsa-reportes-api/SaludSa.Reportes.Core.PruebasUnitarias/SaludSa.Reportes.Core.PruebasUnitarias.csproj",
    "tests/saludsa-reportes-api/SaludSa.Reportes.Infraestructura.PruebasUnitarias/SaludSa.Reportes.Infraestructura.PruebasUnitarias.csproj",
    "tests/saludsa-reportes-api/SaludSa.Reportes.Api.PruebasUnitarias/SaludSa.Reportes.Api.PruebasUnitarias.csproj",
    "tests/saludsa-autenticacion-api/SaludSa.Autenticacion.Core.PruebasUnitarias/SaludSa.Autenticacion.Core.PruebasUnitarias.csproj",
    "tests/saludsa-catalogos-api/SaludSa.Catalogos.Core.PruebasUnitarias/SaludSa.Catalogos.Core.PruebasUnitarias.csproj",
    "tests/saludsa-digitalizacion-api/SaludSa.Digitalizacion.Core.PruebasUnitarias/SaludSa.Digitalizacion.Core.PruebasUnitarias.csproj",
    "tests/saludsa-menu-api/SaludSa.Menu.Core.PruebasUnitarias/SaludSa.Menu.Core.PruebasUnitarias.csproj",
    "tests/saludsa-perfil-api/SaludSa.Perfil.Core.PruebasUnitarias/SaludSa.Perfil.Core.PruebasUnitarias.csproj",
    "tests/saludsa-perfil-api/SaludSa.Perfil.Api.PruebasUnitarias/SaludSa.Perfil.Api.PruebasUnitarias.csproj",
    "tests/saludsa-usuarios-api/SaludSa.Usuarios.Core.PruebasUnitarias/SaludSa.Usuarios.Core.PruebasUnitarias.csproj",
    "tests/saludsa-usuarios-api/SaludSa.Usuarios.Infraestructura.PruebasUnitarias/SaludSa.Usuarios.Infraestructura.PruebasUnitarias.csproj",
    "tests/saludsa-usuarios-api/SaludSa.Usuarios.Api.PruebasUnitarias/SaludSa.Usuarios.Api.PruebasUnitarias.csproj",
    "tests/saludsa-ventas-api/SaludSa.Ventas.Core.PruebasUnitarias/SaludSa.Ventas.Core.PruebasUnitarias.csproj",
    "tests/saludsa-ventas-api/SaludSa.Ventas.Infraestructura.PruebasUnitarias/SaludSa.Ventas.Infraestructura.PruebasUnitarias.csproj",
    "tests/saludsa-conexion-externa-api/SaludSa.ConexionExterna.Core.PruebasUnitarias/SaludSa.ConexionExterna.Core.PruebasUnitarias.csproj",
    "tests/saludsa-conexion-externa-api/SaludSa.ConexionExterna.Infraestructura.PruebasUnitarias/SaludSa.ConexionExterna.Infraestructura.PruebasUnitarias.csproj",
    "tests/saludsa-conexion-externa-api/SaludSa.ConexionExterna.Api.PruebasUnitarias/SaludSa.ConexionExterna.Api.PruebasUnitarias.csproj"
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
    Write-Host "Directorio de resultados creado: $ResultsDirectory" -ForegroundColor Green
}

if (-not (Test-Path $CoverletSettings)) {
    Write-Warning "Archivo de configuracion de coverlet no encontrado: $CoverletSettings"
}

$totalProjects = $testProjects.Count
$successCount = 0
$failedProjects = @()

Write-Host "Se ejecutaran tests para $totalProjects proyectos" -ForegroundColor Yellow
Write-Host ""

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
            dotnet restore "$project" | Out-Null
            Write-Host "   Compilando..." -ForegroundColor Yellow
            dotnet build "$project" -c $Configuration --no-restore | Out-Null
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

Write-Host "RESUMEN DE EJECUCION" -ForegroundColor Cyan
Write-Host "   Total de proyectos: $totalProjects"
Write-Host "   Exitosos: $successCount" -ForegroundColor Green
Write-Host "   Fallidos: $($failedProjects.Count)" -ForegroundColor $(if ($failedProjects.Count -gt 0) { "Red" } else { "Green" })

if ($failedProjects.Count -gt 0) {
    Write-Host ""
    Write-Host "   Proyectos con errores:" -ForegroundColor Red
    foreach ($failed in $failedProjects) {
        Write-Host "      - $failed" -ForegroundColor Red
    }
    exit 1
}

Write-Host ""
Write-Host "Todos los tests se ejecutaron exitosamente" -ForegroundColor Green

# Buscar archivos de cobertura generados
$coverageFiles = Get-ChildItem -Path $ResultsDirectory -Filter "coverage.cobertura.xml" -Recurse -ErrorAction SilentlyContinue

if ($coverageFiles.Count -gt 0) {
    Write-Host ""
    Write-Host "ARCHIVOS DE COBERTURA GENERADOS: $($coverageFiles.Count)" -ForegroundColor Cyan

    if (-not (Get-Command reportgenerator -ErrorAction SilentlyContinue)) {
        Write-Host "Instalando ReportGenerator..." -ForegroundColor Yellow
        dotnet tool install --global dotnet-reportgenerator-globaltool
    }

    Write-Host "Consolidando reportes de cobertura..." -ForegroundColor Yellow
    # Usar patrón glob para evitar "nombre de archivo demasiado largo" con muchos archivos
    $coveragePattern = Join-Path $ResultsDirectory "**\coverage.cobertura.xml"
    $consolidatedCoverageDir = Join-Path $ResultsDirectory "consolidated"

    if (Test-Path $consolidatedCoverageDir) {
        Remove-Item -Path $consolidatedCoverageDir -Recurse -Force
    }
    New-Item -Path $consolidatedCoverageDir -ItemType Directory | Out-Null

    reportgenerator `
        "-reports:$coveragePattern" `
        "-targetdir:$consolidatedCoverageDir" `
        "-reporttypes:Cobertura" `
        "-verbosity:Warning"

    if ($LASTEXITCODE -eq 0) {
        $consolidatedFile = Join-Path $consolidatedCoverageDir "Cobertura.xml"
        if (Test-Path $consolidatedFile) {
            $finalCoverageFile = Join-Path $ResultsDirectory "coverage.cobertura.xml"
            Copy-Item -Path $consolidatedFile -Destination $finalCoverageFile -Force
            Write-Host "Reporte consolidado generado: $finalCoverageFile" -ForegroundColor Green
        } else {
            Write-Warning "No se pudo generar el archivo consolidado"
        }
    } else {
        Write-Warning "Error al consolidar reportes con reportgenerator"
    }
} else {
    Write-Warning "No se encontraron archivos de cobertura"
}

exit 0
