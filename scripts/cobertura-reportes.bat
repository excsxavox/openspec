@echo off
REM Genera reporte de cobertura de Reportes (sin depender de PowerShell)

if "%1"=="-Limpiar" (
    echo Limpiando TestResults...
    rmdir /s /q TestResults 2>nul
)

echo Ejecutando tests con cobertura...
dotnet test src/saludsa-reportes-api/SaludSa.Reportes.Api.sln --collect:"XPlat Code Coverage" --results-directory ./TestResults
if errorlevel 1 exit /b 1

echo Restaurando herramientas locales...
dotnet tool restore

echo Generando reporte HTML...
dotnet reportgenerator "-reports:TestResults\**\coverage.cobertura.xml" "-targetdir:CoverageReport" "-reporttypes:Html"

echo Reporte generado en CoverageReport\index.html
