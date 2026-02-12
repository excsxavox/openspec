@echo off
REM Ejecuta tests de Reportes con cobertura (evita politica de ejecucion de PowerShell)
powershell -ExecutionPolicy Bypass -File "%~dp0ejecutar-tests-reportes.ps1" %*
