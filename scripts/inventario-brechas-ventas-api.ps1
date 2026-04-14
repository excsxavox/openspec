#Requires -Version 5.1
<#
.SYNOPSIS
    Inventario reproducible de brechas de pruebas en saludsa-ventas-api (Core, Api, Infraestructura).

.DESCRIPTION
    Lista casos de uso sin archivo *CasoDeUsoPruebasUnitarias.cs, controladores sin
    *ControladorPruebasUnitarias.cs (excluye VentasControladorBase) y repositorios Infra
    sin *RepositorioPruebasUnitarias.cs.

    Con -CoberturaCoreXml (y opcionalmente -CoberturaInfraXml / -CoberturaApiXml), ordena
    clases del informe Cobertura por menor line-rate, excluyendo rutas obj/bin y generadores.

.PARAMETER RaizRepo
    Raíz del repositorio api-nexsa. Por defecto: padre de la carpeta scripts.

.PARAMETER CoberturaCoreXml
    Ruta a coverage.cobertura.xml del proyecto Core (Coverlet / XPlat Code Coverage).

.PARAMETER CoberturaInfraXml
    Ruta a coverage.cobertura.xml de Infraestructura.

.PARAMETER CoberturaApiXml
    Ruta a coverage.cobertura.xml de Api.

.PARAMETER PeorClasesN
    Cuántas clases listar por cada XML de cobertura (orden ascendente por line-rate).

.PARAMETER Salida
    Si se indica, escribe el informe en ese archivo UTF-8 además de la consola.
#>
[CmdletBinding()]
param(
    [string] $RaizRepo = "",
    [string] $CoberturaCoreXml = "",
    [string] $CoberturaInfraXml = "",
    [string] $CoberturaApiXml = "",
    [int] $PeorClasesN = 40,
    [string] $Salida = ""
)

$ErrorActionPreference = "Stop"

function Escribir-Linea {
    param([string] $Texto)
    if ($script:bufferSalida -ne $null) {
        [void] $script:bufferSalida.AppendLine($Texto)
    }
    Write-Output $Texto
}

function DebeOmitirRutaCobertura {
    param([string] $RutaArchivo)
    if ([string]::IsNullOrWhiteSpace($RutaArchivo)) { return $true }
    $n = $RutaArchivo.Replace("/", "\")
    if ($n -match '\\obj\\' -or $n -match '\\bin\\') { return $true }
    if ($n -match 'RegexGenerator') { return $true }
    return $false
}

function Obtener-PeoresClasesDesdeCobertura {
    param(
        [string] $RutaXml,
        [string] $EtiquetaPaquete,
        [int] $TopN
    )
    if ([string]::IsNullOrWhiteSpace($RutaXml) -or -not (Test-Path -LiteralPath $RutaXml)) {
        return @()
    }
    [xml] $doc = Get-Content -LiteralPath $RutaXml -Encoding UTF8
    $lista = New-Object System.Collections.Generic.List[object]
    foreach ($paquete in $doc.coverage.packages.package) {
        $nombrePaquete = [string] $paquete.name
        if ($EtiquetaPaquete -and $nombrePaquete -notmatch [regex]::Escape($EtiquetaPaquete)) {
            continue
        }
        foreach ($clase in $paquete.classes.class) {
            $fn = [string] $clase.filename
            if (DebeOmitirRutaCobertura -RutaArchivo $fn) { continue }
            $lr = 0.0
            [void] [double]::TryParse([string] $clase."line-rate", [System.Globalization.NumberStyles]::Any, [System.Globalization.CultureInfo]::InvariantCulture, [ref] $lr)
            $br = 0.0
            [void] [double]::TryParse([string] $clase."branch-rate", [System.Globalization.NumberStyles]::Any, [System.Globalization.CultureInfo]::InvariantCulture, [ref] $br)
            $lista.Add([pscustomobject]@{
                    Nombre   = [string] $clase.name
                    Archivo  = $fn
                    LineRate = $lr
                    BranchRate = $br
                })
        }
    }
    return @($lista | Sort-Object LineRate, Nombre | Select-Object -First $TopN)
}

if ([string]::IsNullOrWhiteSpace($RaizRepo)) {
    $RaizRepo = Split-Path -Parent $PSScriptRoot
}

$script:bufferSalida = $null
if (-not [string]::IsNullOrWhiteSpace($Salida)) {
    $script:bufferSalida = New-Object System.Text.StringBuilder
}

$coreSrc = Join-Path $RaizRepo "src\saludsa-ventas-api\SaludSa.Ventas.Core"
$coreTests = Join-Path $RaizRepo "tests\saludsa-ventas-api\SaludSa.Ventas.Core.PruebasUnitarias"
$apiSrc = Join-Path $RaizRepo "src\saludsa-ventas-api\SaludSa.Ventas.Api"
$apiTests = Join-Path $RaizRepo "tests\saludsa-ventas-api\SaludSa.Ventas.Api.PruebasUnitarias"
$infraSrc = Join-Path $RaizRepo "src\saludsa-ventas-api\SaludSa.Ventas.Infraestructura\Repositorios"
$infraTests = Join-Path $RaizRepo "tests\saludsa-ventas-api\SaludSa.Ventas.Infraestructura.PruebasUnitarias"

foreach ($ruta in @($coreSrc, $coreTests, $apiSrc, $apiTests, $infraSrc, $infraTests)) {
    if (-not (Test-Path -LiteralPath $ruta)) {
        throw "No existe la ruta esperada: $ruta"
    }
}

# --- Core: casos de uso concretos (sin Puertos, sin interfaces I*.cs) ---
$casosUso = Get-ChildItem -Path $coreSrc -Recurse -Filter "*CasoDeUso.cs" |
    Where-Object {
        $_.FullName -notmatch '[\\/]Puertos[\\/]' -and
        $_.Name -notmatch '^I'
    } |
    Sort-Object FullName

$sinPruebaCore = New-Object System.Collections.Generic.List[string]
foreach ($f in $casosUso) {
    $base = $f.BaseName
    $patronPrueba = "${base}PruebasUnitarias.cs"
    $existe = Get-ChildItem -Path $coreTests -Recurse -Filter $patronPrueba -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $existe) {
        [void] $sinPruebaCore.Add($base)
    }
}

Escribir-Linea "=== SaludSa.Ventas.Core: casos de uso sin *CasoDeUsoPruebasUnitarias.cs ==="
Escribir-Linea ("Total casos de uso (concretos, excl. Puertos): {0}" -f $casosUso.Count)
Escribir-Linea ("Sin archivo de prueba dedicado: {0}" -f $sinPruebaCore.Count)
$sinPruebaCore | ForEach-Object { Escribir-Linea "  - $_" }

# --- Api: controladores ---
$controladores = Get-ChildItem -Path $apiSrc -Recurse -Filter "*Controlador.cs" |
    Where-Object { $_.Name -ne "VentasControladorBase.cs" } |
    Sort-Object FullName

$sinPruebaApi = New-Object System.Collections.Generic.List[string]
foreach ($f in $controladores) {
    $base = $f.BaseName
    $patronPrueba = "${base}PruebasUnitarias.cs"
    $existe = Get-ChildItem -Path $apiTests -Recurse -Filter $patronPrueba -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $existe) {
        [void] $sinPruebaApi.Add($base)
    }
}

Escribir-Linea ""
Escribir-Linea "=== SaludSa.Ventas.Api: controladores sin *ControladorPruebasUnitarias.cs (excl. VentasControladorBase) ==="
Escribir-Linea ("Total controladores: {0}" -f $controladores.Count)
Escribir-Linea ("Sin archivo de prueba dedicado: {0}" -f $sinPruebaApi.Count)
$sinPruebaApi | ForEach-Object { Escribir-Linea "  - $_" }

# --- Infra: repositorios ---
$repos = Get-ChildItem -Path $infraSrc -Recurse -Filter "*Repositorio.cs" |
    ForEach-Object { $_.BaseName } |
    Sort-Object -Unique

$sinPruebaInfra = New-Object System.Collections.Generic.List[string]
foreach ($r in $repos) {
    $patronPrueba = "${r}PruebasUnitarias.cs"
    $existe = Get-ChildItem -Path $infraTests -Recurse -Filter $patronPrueba -ErrorAction SilentlyContinue | Select-Object -First 1
    if (-not $existe) {
        [void] $sinPruebaInfra.Add($r)
    }
}

Escribir-Linea ""
Escribir-Linea "=== SaludSa.Ventas.Infraestructura: repositorios sin *RepositorioPruebasUnitarias.cs ==="
Escribir-Linea ("Total repositorios: {0}" -f $repos.Count)
Escribir-Linea ("Sin archivo de prueba dedicado: {0}" -f $sinPruebaInfra.Count)
$sinPruebaInfra | ForEach-Object { Escribir-Linea "  - $_" }

# --- Cobertura (opcional) ---
function Emitir-SeccionCobertura {
    param(
        [string] $Titulo,
        [string] $RutaXml,
        [string] $FiltroPaquete
    )
    Escribir-Linea ""
    Escribir-Linea "=== $Titulo ==="
    if ([string]::IsNullOrWhiteSpace($RutaXml)) {
        Escribir-Linea "(Sin ruta de XML: omita el parametro o proporcione un archivo .cobertura.xml.)"
        return
    }
    if (-not (Test-Path -LiteralPath $RutaXml)) {
        Escribir-Linea "Archivo no encontrado: $RutaXml"
        return
    }
    $peores = Obtener-PeoresClasesDesdeCobertura -RutaXml $RutaXml -EtiquetaPaquete $FiltroPaquete -TopN $PeorClasesN
    Escribir-Linea ("Peores {0} clases por line-rate (obj/bin/RegexGenerator excluidos):" -f $peores.Count)
    foreach ($c in $peores) {
        $pct = [math]::Round(100.0 * [double] $c.LineRate, 1)
        Escribir-Linea ("  {0}% lineas | {1}" -f $pct, $c.Nombre)
        if (-not [string]::IsNullOrWhiteSpace($c.Archivo)) {
            Escribir-Linea ("    {0}" -f $c.Archivo)
        }
    }
}

Emitir-SeccionCobertura -Titulo "Cobertura Core (param -CoberturaCoreXml)" -RutaXml $CoberturaCoreXml -FiltroPaquete "SaludSa.Ventas.Core"
Emitir-SeccionCobertura -Titulo "Cobertura Infraestructura (-CoberturaInfraXml)" -RutaXml $CoberturaInfraXml -FiltroPaquete "SaludSa.Ventas.Infraestructura"
Emitir-SeccionCobertura -Titulo "Cobertura Api (-CoberturaApiXml)" -RutaXml $CoberturaApiXml -FiltroPaquete "SaludSa.Ventas.Api"

if ($script:bufferSalida -ne $null) {
    [System.IO.File]::WriteAllText($Salida, $script:bufferSalida.ToString(), [System.Text.UTF8Encoding]::new($false))
    Write-Output ""
    Write-Output "Informe guardado en: $Salida"
}
