# Librería nativa de wkhtmltopdf

Este directorio contiene la librería nativa `libwkhtmltox.dll` necesaria para que DinkToPdf funcione correctamente en Windows.

## Ubicación

- **Origen**: `src/saludsa-ventas-api/SaludSa.Ventas.Api/libs/libwkhtmltox.dll`
- **Destino (automático)**: `bin/Debug/net10.0/libwkhtmltox.dll` (se copia automáticamente al compilar)

## Configuración

El archivo `SaludSa.Ventas.Api.csproj` está configurado para copiar automáticamente este DLL al directorio de salida durante la compilación (solo en Windows).

El DLL está incluido en el repositorio Git, por lo que al clonar el proyecto ya estará disponible.

## Linux

Para Linux, instala wkhtmltopdf usando el gestor de paquetes:

```bash
# Ubuntu/Debian
sudo apt-get update
sudo apt-get install -y wkhtmltopdf

# CentOS/RHEL
sudo yum install -y wkhtmltopdf
```

## Notas

- El DLL es específico para Windows 64-bit
- El tamaño del archivo es aproximadamente 29 MB

