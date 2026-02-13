param(
    [Parameter(Mandatory=$false)]
    [string]$Proyecto = "",
    [Parameter(Mandatory=$false)]
    [string]$SonarUrl = "",
    [Parameter(Mandatory=$false)]
    [string]$SonarToken = "",
    [string]$ProjectKey = "api-nexsa",
    [string]$ProjectName = "api-nexsa",
    [string]$ProjectVersion = "local-$(Get-Date -Format 'yyyyMMdd-HHmmss')",
    [string]$Configuration = "Release",
    [string]$Branch = ""
)

# --- Validar Python y pip ---
Write-Host "✓ Python y pip configurados correctamente"

# --- Credenciales SonarQube ---
if ([string]::IsNullOrEmpty($SonarUrl)) {
    $SonarUrl = $env.SONAR_URL
}
if ([string]::IsNullOrEmpty($SonarToken)) {
    $SonarToken = $env.SONAR_TOKEN
}

if ([string]::IsNullOrEmpty($SonarUrl) -or [string]::IsNullOrEmpty($SonarToken)) {
    Write-Error "✗ SonarUrl y SonarToken deben estar configurados como parámetros o variables de entorno"
    exit 1
}

# --- Detección de rama Git ---
if ([string]::IsNullOrEmpty($Branch)) {
    try {
        $Branch = (git branch --show-current).Trim()
        if ([string]::IsNullOrEmpty($Branch)) {
            Write-Warning "⚠ No se pudo detectar la rama actual de Git. Usando 'main' por defecto."
            $Branch = "main"
        }
    } catch {
        Write-Warning "⚠ Error al detectar la rama de Git: $($_.Exception.Message). Usando 'main' por defecto."
        $Branch = "main"
    }
}
Write-Host "Rama actual: $Branch"

# --- Mapeo de proyectos y rutas de origen ---
$projectMappings = @{
    "catalogos" = "src/saludsa-catalogos-api";
    "ventas" = "src/saludsa-ventas-api";
    "seguridad" = "src/saludsa-seguridad-api";
    "reportes" = "src/saludsa-reportes-api";
    "autenticacion" = "src/saludsa-autenticacion-api";
    "perfil" = "src/saludsa-perfil-api";
    "usuarios" = "src/saludsa-usuarios-api";
    "compartido" = "src/SaludSa.Compartido";
    "api-nexsa" = "src"; # Para análisis de todo el proyecto
}

$sourcesPath = $projectMappings[$Proyecto.ToLower()]
if ([string]::IsNullOrEmpty($sourcesPath)) {
    Write-Error "✗ Proyecto '$Proyecto' no reconocido. Proyectos válidos: $($projectMappings.Keys -join ', ')"
    exit 1
}

# --- Instalación de dotnet-sonarscanner (si no está instalado) ---
if (-not (Get-Command dotnet-sonarscanner -ErrorAction SilentlyContinue)) {
    Write-Host "📦 Instalando dotnet-sonarscanner..."
    dotnet tool install --global dotnet-sonarscanner
    if (-not (Get-Command dotnet-sonarscanner -ErrorAction SilentlyContinue)) {
        Write-Error "✗ Fallo al instalar dotnet-sonarscanner. Asegúrate de que .NET SDK esté en tu PATH."
        exit 1
    }
}

# --- Limpiar archivos de cobertura antiguos ANTES de ejecutar pruebas o SonarQube ---
Write-Host "🧹 Limpiando archivos de cobertura antiguos..."
try {
    $coveragePaths = @(
        "**/coverage.opencover.xml",
        "**/coverage.cobertura.xml",
        "**/TestResults/**/coverage.*",
        "**/TestResults/**/*.coverage",
        "**/TestResults/**/*.coveragexml"
    )
    
    foreach ($pattern in $coveragePaths) {
        $files = Get-ChildItem -Path . -Filter $pattern -Recurse -ErrorAction SilentlyContinue
        foreach ($file in $files) {
            Write-Host "  Eliminando: $($file.FullName)"
            Remove-Item -Path $file.FullName -Force -ErrorAction SilentlyContinue
        }
    }
    
    # Limpiar directorios TestResults vacíos
    $testResultsDirs = Get-ChildItem -Path . -Directory -Filter "TestResults" -Recurse -ErrorAction SilentlyContinue
    foreach ($dir in $testResultsDirs) {
        if ((Get-ChildItem -Path $dir.FullName -Recurse -ErrorAction SilentlyContinue | Measure-Object).Count -eq 0) {
            Write-Host "  Eliminando directorio vacío: $($dir.FullName)"
            Remove-Item -Path $dir.FullName -Force -Recurse -ErrorAction SilentlyContinue
        }
    }
    
    Write-Host "✅ Limpieza de archivos de cobertura completada"
} catch {
    Write-Warning "⚠ Advertencia al limpiar archivos de cobertura: $($_.Exception.Message)"
}

# --- Ejecutar SonarQube Begin ---
Write-Host "🔍 Ejecutando sonarscanner begin..."
try {
    dotnet sonarscanner begin `
        /k:"$ProjectKey" `
        /n:"$ProjectName" `
        /v:"$ProjectVersion" `
        /d:sonar.host.url="$SonarUrl" `
        /d:sonar.login="$SonarToken" `
        /d:sonar.branch.name="$Branch" `
        /d:sonar.sources="$sourcesPath" `
        /d:sonar.inclusions="$sourcesPath/**" `
        /d:sonar.exclusions="**/bin/**,**/obj/**,**/*.csproj,**/*.sln,**/tests/**,**/tools/**,**/PruebasUnitarias/**,**/sonar/**,**/scripts/**,**/Migrations/**" `
        /d:sonar.verbose=true
} catch {
    Write-Error "✗ Error al ejecutar sonarscanner begin: $($_.Exception.Message)"
    exit 1
}

# --- Restaurar y Construir ---
Write-Host "🔨 Restaurando y construyendo el proyecto..."
try {
    if ($Proyecto.ToLower() -eq "api-nexsa") {
        # Para el proyecto completo, buscar y construir todas las soluciones
        $solutions = Get-ChildItem -Path "src" -Filter "*.sln" -Recurse
        if ($solutions.Count -eq 0) {
            Write-Warning "⚠ No se encontraron archivos .sln. Construyendo proyectos individuales..."
            $csprojFiles = Get-ChildItem -Path "src" -Filter "*.csproj" -Recurse | Where-Object { $_.FullName -notmatch "\\bin\\|\\obj\\" }
            foreach ($csproj in $csprojFiles) {
                Write-Host "  Construyendo: $($csproj.Name)"
                dotnet restore "$($csproj.FullName)" | Out-Null
                dotnet build "$($csproj.FullName)" -c $Configuration --no-restore | Out-Null
            }
        } else {
            foreach ($solution in $solutions) {
                Write-Host "  Construyendo solución: $($solution.Name)"
                dotnet restore "$($solution.FullName)" | Out-Null
                dotnet build "$($solution.FullName)" -c $Configuration --no-restore | Out-Null
            }
        }
    } else {
        # Para un proyecto específico, buscar la solución correspondiente o el csproj
        $solutionPath = Get-ChildItem -Path "$sourcesPath" -Filter "*.sln" -Recurse | Select-Object -First 1 | ForEach-Object FullName
        if (-not [string]::IsNullOrEmpty($solutionPath)) {
            Write-Host "  Construyendo solución: $solutionPath"
            dotnet restore "$solutionPath" | Out-Null
            dotnet build "$solutionPath" -c $Configuration --no-restore | Out-Null
        } else {
            $csprojPath = Get-ChildItem -Path "$sourcesPath" -Filter "*.csproj" -Recurse | Where-Object { $_.FullName -notmatch "\\bin\\|\\obj\\" } | Select-Object -First 1 | ForEach-Object FullName
            if ([string]::IsNullOrEmpty($csprojPath)) {
                Write-Error "✗ No se encontró el archivo .csproj para el proyecto '$Proyecto' en '$sourcesPath'."
                exit 1
            }
            Write-Host "  Construyendo proyecto: $csprojPath"
            dotnet restore "$csprojPath" | Out-Null
            dotnet build "$csprojPath" -c $Configuration --no-restore | Out-Null
        }
    }
    Write-Host "✅ Compilación completada exitosamente"
} catch {
    Write-Error "✗ Error al compilar proyecto: $($_.Exception.Message)"
    exit 1
}

# --- Ejecutar SonarQube End ---
Write-Host "📤 Ejecutando sonarscanner end..."
try {
    dotnet sonarscanner end /d:sonar.login="$SonarToken"
} catch {
    Write-Error "✗ Error al ejecutar sonarscanner end: $($_.Exception.Message)"
    exit 1
}

Write-Host "✅ Análisis de SonarQube completado."

# --- Exportar y filtrar issues ---
Write-Host "📊 Exportando issues desde SonarQube..."
$outputDir = "sonar_report"
if (-not (Test-Path $outputDir)) {
    New-Item -Path $outputDir -ItemType Directory | Out-Null
}

$allIssuesJsonFile = Join-Path $outputDir "all_issues.json"
$allIssuesCsvFile = Join-Path $outputDir "all_issues.csv"
$generalSummaryFile = Join-Path $outputDir "general_summary.txt"

try {
    python sonar/scripts/sonar_issues_exporter.py `
        --token "$SonarToken" `
        --host "$SonarUrl" `
        --project "$ProjectKey" `
        --branch "$Branch" `
        --output "$allIssuesCsvFile" `
        --json-output "$allIssuesJsonFile"
} catch {
    Write-Error "✗ Error al exportar issues con sonar_issues_exporter.py: $($_.Exception.Message)"
    exit 1
}

if (-not (Test-Path $allIssuesJsonFile)) {
    Write-Warning "⚠ No se generó el archivo JSON de issues. No se pueden generar informes por usuario."
    exit 0
}

# Generar resumen general
Write-Host "📋 Generando resumen general de issues..."
try {
    if (Test-Path $allIssuesCsvFile) {
        python sonar/scripts/generate_summary.py "$allIssuesCsvFile"
        $summaryJsonFile = $allIssuesCsvFile.Replace('.csv', '_summary.json')
        if (Test-Path $summaryJsonFile) {
            Get-Content $summaryJsonFile | ConvertFrom-Json | ConvertTo-Json -Depth 10
        }
    } else {
        Write-Warning "⚠ No se encontró el archivo CSV de issues: $allIssuesCsvFile"
    }
} catch {
    Write-Error "✗ Error al generar resumen general: $($_.Exception.Message)"
}

# Identificar autores únicos y generar informes individuales
Write-Host "👥 Identificando autores únicos y generando informes individuales..."
$uniqueAuthors = @{}
$issuesData = Get-Content "$allIssuesJsonFile" | ConvertFrom-Json
foreach ($issue in $issuesData) {
    if ($issue.author) {
        $uniqueAuthors[$issue.author] = $true
    }
}

if ($uniqueAuthors.Count -eq 0) {
    Write-Host "⚠ No se encontraron autores en los issues exportados."
} else {
    foreach ($author in $uniqueAuthors.Keys) {
        $authorClean = ($author -replace '[^a-zA-Z0-9]', '_').ToLower()
        $authorDir = Join-Path $outputDir $authorClean
        if (-not (Test-Path $authorDir)) {
            New-Item -Path $authorDir -ItemType Directory | Out-Null
        }

        $authorJsonFile = Join-Path $authorDir "$authorClean`_issues.json"
        $authorCsvFile = Join-Path $authorDir "$authorClean`_issues.csv"
        $authorSummaryFile = Join-Path $authorDir "$authorClean`_summary.txt"

        Write-Host "📝 Generando informe para el autor: $author"
        try {
            python sonar/scripts/filter_by_author.py `
                --input "$allIssuesJsonFile" `
                --authors "$author" `
                --output-json "$authorJsonFile" `
                --output-csv "$authorCsvFile"
            
            if (Test-Path $authorCsvFile) {
                python sonar/scripts/generate_summary.py "$authorCsvFile"
                $summaryJsonFile = $authorCsvFile.Replace('.csv', '_summary.json')
                if (Test-Path $summaryJsonFile) {
                    Write-Host "Informe de resumen para ${author}:"
                    Get-Content $summaryJsonFile | ConvertFrom-Json | ConvertTo-Json -Depth 10
                }
            } else {
                Write-Host "No se encontraron issues para el autor $author."
            }
        } catch {
            Write-Error "✗ Error al generar informe para el autor ${author}: $($_.Exception.Message)"
        }
    }
}

Write-Host "✅ Proceso completado. Los informes se encuentran en la carpeta '$outputDir'."
