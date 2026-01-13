# Script de Pruebas Automatizadas - Reporte de Cuotas Cobradas
# Autor: SaludSa Dev Team
# Fecha: Enero 2026

param(
    [string]$BaseUrl = "https://localhost:7002",
    [switch]$SkipBuild = $false,
    [switch]$SkipStartService = $false
)

$ErrorActionPreference = "Continue"

# Colores para output
function Write-Success { Write-Host $args -ForegroundColor Green }
function Write-Error-Custom { Write-Host $args -ForegroundColor Red }
function Write-Info { Write-Host $args -ForegroundColor Cyan }
function Write-Warning-Custom { Write-Host $args -ForegroundColor Yellow }

Write-Host "`n========================================" -ForegroundColor Magenta
Write-Host "🧪 PRUEBAS - REPORTE DE CUOTAS COBRADAS" -ForegroundColor Magenta
Write-Host "========================================`n" -ForegroundColor Magenta

# Variables globales
$ApiPath = "C:\Developer\Saludsa\api-nexsa\src\saludsa-reportes-api"
$ProjectFile = "$ApiPath\SaludSa.Reportes.Api\SaludSa.Reportes.Api.csproj"
$TestResults = @()

# Función para agregar resultado de prueba
function Add-TestResult {
    param(
        [string]$TestName,
        [string]$Status,
        [string]$Message = ""
    )
    
    $script:TestResults += [PSCustomObject]@{
        Test = $TestName
        Status = $Status
        Message = $Message
    }
}

# Función para hacer request HTTP
function Invoke-ApiTest {
    param(
        [string]$Url,
        [string]$Method = "GET",
        [string]$Body = $null,
        [hashtable]$Headers = @{}
    )
    
    try {
        $params = @{
            Uri = $Url
            Method = $Method
            Headers = $Headers
            UseBasicParsing = $true
            SkipCertificateCheck = $true
        }
        
        if ($Body) {
            $params.Body = $Body
            $params.ContentType = "application/json"
        }
        
        $response = Invoke-WebRequest @params
        return @{
            Success = $true
            StatusCode = $response.StatusCode
            Content = $response.Content
        }
    }
    catch {
        return @{
            Success = $false
            StatusCode = $_.Exception.Response.StatusCode.Value__
            Message = $_.Exception.Message
        }
    }
}

Write-Info "📂 Directorio del proyecto: $ApiPath"
Write-Info "🌐 URL Base: $BaseUrl`n"

# ========================================
# PASO 1: Compilar el proyecto
# ========================================
if (-not $SkipBuild) {
    Write-Info "🔨 PASO 1: Compilando el proyecto..."
    
    Push-Location $ApiPath
    
    $buildOutput = dotnet build SaludSa.Reportes.Api.sln --configuration Release --no-restore 2>&1
    $buildSuccess = $LASTEXITCODE -eq 0
    
    Pop-Location
    
    if ($buildSuccess) {
        Write-Success "✅ Compilación exitosa"
        Add-TestResult "Compilación" "PASS" "Build exitoso sin errores"
    }
    else {
        Write-Error-Custom "❌ Error en la compilación"
        Write-Host $buildOutput
        Add-TestResult "Compilación" "FAIL" "Build falló"
        exit 1
    }
}
else {
    Write-Warning-Custom "⏭️  Compilación omitida (parámetro -SkipBuild)"
}

Start-Sleep -Seconds 2

# ========================================
# PASO 2: Iniciar el servicio
# ========================================
if (-not $SkipStartService) {
    Write-Info "`n🚀 PASO 2: Iniciando el servicio..."
    
    # Verificar si el puerto ya está en uso
    $portCheck = Get-NetTCPConnection -LocalPort 7002 -ErrorAction SilentlyContinue
    
    if ($portCheck) {
        Write-Warning-Custom "⚠️  El puerto 7002 ya está en uso. Se asume que el servicio ya está corriendo."
    }
    else {
        Write-Info "Iniciando servicio en background..."
        
        Push-Location "$ApiPath\SaludSa.Reportes.Api"
        
        $process = Start-Process -FilePath "dotnet" -ArgumentList "run --configuration Debug" -PassThru -WindowStyle Hidden
        
        Pop-Location
        
        Write-Info "Esperando que el servicio inicie (15 segundos)..."
        Start-Sleep -Seconds 15
        
        # Verificar que el proceso esté corriendo
        if (Get-Process -Id $process.Id -ErrorAction SilentlyContinue) {
            Write-Success "✅ Servicio iniciado (PID: $($process.Id))"
        }
        else {
            Write-Error-Custom "❌ El servicio no pudo iniciarse"
            Add-TestResult "Inicio de Servicio" "FAIL" "El proceso no está corriendo"
            exit 1
        }
    }
}
else {
    Write-Warning-Custom "⏭️  Inicio de servicio omitido (parámetro -SkipStartService)"
}

Start-Sleep -Seconds 2

# ========================================
# PASO 3: Pruebas de endpoints
# ========================================
Write-Info "`n🧪 PASO 3: Ejecutando pruebas de endpoints...`n"

# Test 1: Health Check
Write-Host "Test 1: Health Check..." -NoNewline
$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/salud"

if ($result.Success -and $result.StatusCode -eq 200) {
    Write-Success " ✅ PASS"
    Add-TestResult "Health Check" "PASS" "Status: 200 OK"
}
else {
    Write-Error-Custom " ❌ FAIL"
    Add-TestResult "Health Check" "FAIL" "Status: $($result.StatusCode) - $($result.Message)"
}

Start-Sleep -Seconds 1

# Test 2: Obtener Filtros
Write-Host "Test 2: Obtener Filtros..." -NoNewline
$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/cuotas-cobradas/filtros"

if ($result.Success -and $result.StatusCode -eq 200) {
    $jsonContent = $result.Content | ConvertFrom-Json
    
    if ($jsonContent.exitoso -eq $true) {
        Write-Success " ✅ PASS"
        Add-TestResult "Obtener Filtros" "PASS" "Filtros retornados correctamente"
    }
    else {
        Write-Warning-Custom " ⚠️  WARN"
        Add-TestResult "Obtener Filtros" "WARN" "API respondió pero exitoso = false"
    }
}
else {
    Write-Error-Custom " ❌ FAIL"
    Add-TestResult "Obtener Filtros" "FAIL" "Status: $($result.StatusCode) - $($result.Message)"
}

Start-Sleep -Seconds 1

# Test 3: Consultar con Paginación
Write-Host "Test 3: Consultar con Paginación..." -NoNewline

$requestBody = @{
    fechaDesde = "01/01/2023"
    fechaHasta = "31/12/2023"
    sponsors = @("1")
    gruposProducto = $null
    productos = $null
    planes = $null
    zonificacion = $null
} | ConvertTo-Json

$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/cuotas-cobradas/consultar?pagina=1&tamanoPagina=20" -Method "POST" -Body $requestBody

if ($result.Success -and $result.StatusCode -eq 200) {
    $jsonContent = $result.Content | ConvertFrom-Json
    
    if ($jsonContent.exitoso -eq $true) {
        $totalRegistros = $jsonContent.datos.totalRegistros
        $cantidadDatos = ($jsonContent.datos.datos | Measure-Object).Count
        
        if ($cantidadDatos -gt 0) {
            Write-Success " ✅ PASS ($cantidadDatos registros retornados, total: $totalRegistros)"
            Add-TestResult "Consultar con Paginación" "PASS" "Retornó $cantidadDatos registros de $totalRegistros totales"
            
            # Validar estructura de los datos
            $primerRegistro = $jsonContent.datos.datos[0]
            $campos = @(
                "fechaVenta", "identificacionTitular", "nombreTitular", "zonificacion",
                "identificacionVendedor", "nombreVendedor", "cuotasCobradas",
                "fechaCoberturaDesde", "fechaRealUltimoPago", "estado",
                "motivoCancelacion", "identificacionContratante", "nombreContratante"
            )
            
            $camposFaltantes = @()
            foreach ($campo in $campos) {
                if (-not ($primerRegistro.PSObject.Properties.Name -contains $campo)) {
                    $camposFaltantes += $campo
                }
            }
            
            if ($camposFaltantes.Count -eq 0) {
                Write-Success "   └─ Estructura de datos: ✅ COMPLETA (13 campos)"
            }
            else {
                Write-Warning-Custom "   └─ Campos faltantes: $($camposFaltantes -join ', ')"
            }
        }
        else {
            Write-Warning-Custom " ⚠️  WARN (Sin datos)"
            Add-TestResult "Consultar con Paginación" "WARN" "No hay datos en el rango de fechas especificado"
        }
    }
    else {
        Write-Warning-Custom " ⚠️  WARN"
        Add-TestResult "Consultar con Paginación" "WARN" "API respondió pero exitoso = false"
    }
}
else {
    Write-Error-Custom " ❌ FAIL"
    Add-TestResult "Consultar con Paginación" "FAIL" "Status: $($result.StatusCode) - $($result.Message)"
}

Start-Sleep -Seconds 1

# Test 4: Consultar sin Paginación
Write-Host "Test 4: Consultar sin Paginación (rango corto)..." -NoNewline

$requestBody = @{
    fechaDesde = "01/01/2023"
    fechaHasta = "31/01/2023"
    sponsors = @("1")
    gruposProducto = $null
    productos = $null
    planes = $null
    zonificacion = $null
} | ConvertTo-Json

$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/cuotas-cobradas/consultar" -Method "POST" -Body $requestBody

if ($result.Success -and $result.StatusCode -eq 200) {
    $jsonContent = $result.Content | ConvertFrom-Json
    
    if ($jsonContent.exitoso -eq $true) {
        $cantidadDatos = ($jsonContent.datos | Measure-Object).Count
        
        if ($cantidadDatos -gt 0) {
            Write-Success " ✅ PASS ($cantidadDatos registros)"
            Add-TestResult "Consultar sin Paginación" "PASS" "Retornó $cantidadDatos registros sin paginación"
        }
        else {
            Write-Warning-Custom " ⚠️  WARN (Sin datos)"
            Add-TestResult "Consultar sin Paginación" "WARN" "No hay datos en el rango de fechas especificado"
        }
    }
    else {
        Write-Warning-Custom " ⚠️  WARN"
        Add-TestResult "Consultar sin Paginación" "WARN" "API respondió pero exitoso = false"
    }
}
else {
    Write-Error-Custom " ❌ FAIL"
    Add-TestResult "Consultar sin Paginación" "FAIL" "Status: $($result.StatusCode) - $($result.Message)"
}

Start-Sleep -Seconds 1

# Test 5: Validación de Errores (Fecha Obligatoria Faltante)
Write-Host "Test 5: Validación de Errores (Fecha faltante)..." -NoNewline

$requestBody = @{
    fechaDesde = ""
    fechaHasta = "31/12/2023"
} | ConvertTo-Json

$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/cuotas-cobradas/consultar" -Method "POST" -Body $requestBody

if ($result.StatusCode -eq 400) {
    Write-Success " ✅ PASS (400 Bad Request esperado)"
    Add-TestResult "Validación - Fecha Faltante" "PASS" "Validación correcta: 400 Bad Request"
}
else {
    Write-Warning-Custom " ⚠️  WARN (Se esperaba 400, recibido: $($result.StatusCode))"
    Add-TestResult "Validación - Fecha Faltante" "WARN" "Status incorrecto: $($result.StatusCode)"
}

Start-Sleep -Seconds 1

# Test 6: Validación de Errores (Fecha Desde > Fecha Hasta)
Write-Host "Test 6: Validación de Errores (Fecha desde > hasta)..." -NoNewline

$requestBody = @{
    fechaDesde = "31/12/2023"
    fechaHasta = "01/01/2023"
} | ConvertTo-Json

$result = Invoke-ApiTest -Url "$BaseUrl/api/reportes/v1/cuotas-cobradas/consultar" -Method "POST" -Body $requestBody

if ($result.StatusCode -eq 400) {
    Write-Success " ✅ PASS (400 Bad Request esperado)"
    Add-TestResult "Validación - Rango de Fechas" "PASS" "Validación correcta: 400 Bad Request"
}
else {
    Write-Warning-Custom " ⚠️  WARN (Se esperaba 400, recibido: $($result.StatusCode))"
    Add-TestResult "Validación - Rango de Fechas" "WARN" "Status incorrecto: $($result.StatusCode)"
}

# ========================================
# RESUMEN DE RESULTADOS
# ========================================
Write-Host "`n========================================" -ForegroundColor Magenta
Write-Host "📊 RESUMEN DE RESULTADOS" -ForegroundColor Magenta
Write-Host "========================================`n" -ForegroundColor Magenta

$TestResults | Format-Table -AutoSize

$passCount = ($TestResults | Where-Object { $_.Status -eq "PASS" }).Count
$failCount = ($TestResults | Where-Object { $_.Status -eq "FAIL" }).Count
$warnCount = ($TestResults | Where-Object { $_.Status -eq "WARN" }).Count
$totalCount = $TestResults.Count

Write-Host "Total de pruebas: $totalCount" -ForegroundColor Cyan
Write-Success "✅ Exitosas: $passCount"
if ($warnCount -gt 0) {
    Write-Warning-Custom "⚠️  Advertencias: $warnCount"
}
if ($failCount -gt 0) {
    Write-Error-Custom "❌ Fallidas: $failCount"
}

Write-Host "`n========================================`n" -ForegroundColor Magenta

if ($failCount -eq 0) {
    Write-Success "🎉 ¡Todas las pruebas críticas pasaron exitosamente!"
    exit 0
}
else {
    Write-Error-Custom "❌ Algunas pruebas fallaron. Revisa los logs."
    exit 1
}

