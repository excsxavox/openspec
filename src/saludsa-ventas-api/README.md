# SaludSa Ventas API

Microservicio para la generación de certificados de venta. Este servicio se encarga de obtener plantillas HTML desde Affinity, reemplazar variables dinámicamente y generar certificados en formato HTML o PDF.

## 📋 Tabla de Contenidos

- [Características](#características)
- [Requisitos Previos](#requisitos-previos)
- [Configuración](#configuración)
- [Generación de Certificados](#generación-de-certificados)
- [Generación de PDF](#generación-de-pdf)
- [Endpoints](#endpoints)
- [Ejemplos de Uso](#ejemplos-de-uso)
- [Arquitectura](#arquitectura)

---

## 🚀 Características

- ✅ Generación de certificados HTML y PDF
- ✅ Integración con Affinity API para obtener plantillas
- ✅ Integración con Catalogos API para variables dinámicas
- ✅ Reemplazo automático de variables en plantillas HTML
- ✅ Soporte para múltiples plantillas (cada una es una página en PDF)
- ✅ Configuración parametrizable por ambiente
- ✅ Logging y auditoría con Event Grid
- ✅ Arquitectura hexagonal (Clean Architecture)
- ✅ Principios SOLID y Clean Code

---

## 📦 Requisitos Previos

### Desarrollo Local

- **.NET 10 SDK** instalado
- **Catalogos API** corriendo (puerto 7006 HTTP, 5006 gRPC)
- **Redis** corriendo (requerido por Catalogos API)
- **Acceso a Affinity API** configurado
- **wkhtmltopdf** (solo Windows, el DLL está incluido en el repositorio)

### Linux/Mac

Para Linux y Mac, instala wkhtmltopdf usando el gestor de paquetes:

```bash
# Ubuntu/Debian
sudo apt-get update
sudo apt-get install -y wkhtmltopdf

# CentOS/RHEL
sudo yum install -y wkhtmltopdf

# macOS (con Homebrew)
brew install wkhtmltopdf
```

---

## ⚙️ Configuración

### appsettings.json

```json
{
  "Certificado": {
    "FormatoSalidaPorDefecto": "pdf"
  },
  "Pdf": {
    "Orientacion": "Portrait",
    "TamanoPapel": "A4",
    "MargenSuperior": 10,
    "MargenInferior": 10,
    "MargenIzquierdo": 10,
    "MargenDerecho": 10,
    "IncluirHeader": true,
    "IncluirFooter": true,
    "TextoHeader": "Página {page} de {toPage}",
    "TextoFooter": "Generado el {date}"
  },
  "gRPC": {
    "CatalogosUrl": "http://localhost:5006"
  },
  "CatalogosApi": {
    "BaseUrl": "http://localhost:7006"
  }
}
```

### Azure Key Vault

Para producción, configura las siguientes claves en Key Vault:

- `Certificado--FormatoSalidaPorDefecto`: Formato por defecto ("html" o "pdf")
- `Pdf--Orientacion`: Orientación del PDF ("Portrait" o "Landscape")
- `Pdf--TamanoPapel`: Tamaño de papel ("A4", "Letter", "Legal", etc.)
- `Pdf--MargenSuperior`: Margen superior en mm
- `Pdf--MargenInferior`: Margen inferior en mm
- `Pdf--MargenIzquierdo`: Margen izquierdo en mm
- `Pdf--MargenDerecho`: Margen derecho en mm
- `Pdf--IncluirHeader`: true/false para incluir header
- `Pdf--IncluirFooter`: true/false para incluir footer
- `Pdf--TextoHeader`: Texto del header (puede incluir {page} y {toPage})
- `Pdf--TextoFooter`: Texto del footer (puede incluir {date})
- `gRPC--CatalogosUrl`: URL del servicio gRPC de Catalogos
- `CatalogosApi--BaseUrl`: URL base del API REST de Catalogos

---

## 📄 Generación de Certificados

### Flujo de Generación

1. **Cliente envía request** con datos del certificado
2. **Servicio consulta Affinity** para obtener plantillas HTML
3. **Servicio consulta Catalogos** para obtener variables dinámicas
4. **Servicio reemplaza variables** en todas las plantillas
5. **Servicio retorna** HTML o PDF según configuración

### Formato de Salida

El formato de salida se determina **únicamente desde la configuración**:

- **Configuración**: Se lee `Certificado:FormatoSalidaPorDefecto` de `appsettings.json`
- **Por defecto**: "pdf" (configurado en `appsettings.json`)
- **Sin valores hardcodeados**: El código no tiene valores por defecto hardcodeados
- **Sin parámetro en request**: El formato NO se puede especificar en el body del request, siempre se usa la configuración

---

## 📑 Generación de PDF

### Características

- **Conversión HTML a PDF**: Usa DinkToPdf (wrapper de wkhtmltopdf)
- **Múltiples plantillas**: Cada plantilla HTML se convierte en una página separada del PDF
- **Page breaks automáticos**: Se agregan automáticamente entre plantillas
- **Configuración flexible**: Todas las opciones son configurables desde `appsettings.json`

### Configuración de PDF

#### Orientación

- `"Portrait"`: Vertical (por defecto)
- `"Landscape"`: Horizontal

#### Tamaño de Papel

- `"A4"`: Tamaño A4 (por defecto)
- `"Letter"`: Carta (8.5" x 11")
- `"Legal"`: Legal (8.5" x 14")
- `"A3"`: Tamaño A3
- `"A5"`: Tamaño A5

#### Márgenes

Se especifican en milímetros (mm). Por defecto: 10mm en todos los lados.

#### Headers y Footers

- **IncluirHeader**: `true`/`false` para mostrar header en cada página
- **IncluirFooter**: `true`/`false` para mostrar footer en cada página
- **TextoHeader**: Texto del header. Variables disponibles:
  - `{page}`: Número de página actual
  - `{toPage}`: Número total de páginas
- **TextoFooter**: Texto del footer. Variables disponibles:
  - `{date}`: Fecha de generación

### Ejemplo de Configuración

```json
{
  "Pdf": {
    "Orientacion": "Portrait",
    "TamanoPapel": "A4",
    "MargenSuperior": 15,
    "MargenInferior": 15,
    "MargenIzquierdo": 20,
    "MargenDerecho": 20,
    "IncluirHeader": true,
    "IncluirFooter": true,
    "TextoHeader": "Certificado de Venta - Página {page} de {toPage}",
    "TextoFooter": "Generado el {date}"
  }
}
```

### Múltiples Plantillas

Cuando Affinity retorna múltiples plantillas HTML:

- Cada plantilla se procesa independientemente
- Se agrega un `page-break-after: always` entre plantillas
- El PDF resultante tendrá una página por cada plantilla
- Ejemplo: Si Affinity retorna 3 plantillas → PDF con 3 páginas

### Librería Nativa (Windows)

En Windows, el proyecto incluye `libwkhtmltox.dll` en `SaludSa.Ventas.Api/libs/`. Este DLL:

- ✅ Está incluido en el repositorio Git (excepción en `.gitignore`)
- ✅ Se copia automáticamente al directorio de salida al compilar
- ✅ No requiere instalación manual adicional

Ver `SaludSa.Ventas.Api/libs/README.md` para más detalles.

---

## 🔌 Endpoints

### POST `/api/ventas/v1/certificado/generar`

Genera un certificado con los datos proporcionados.

#### Request Body

```json
{
  "idEmpresa": 123,
  "idTipoCliente": 1,
  "idPlan": 169,
  "idTipoPago": 1,
  "nombresCompletos": "Juan Carlos Pérez López",
  "numeroIdentificacion": "0912345678"
}
```

**Campos requeridos:**
- `idEmpresa`: ID de la empresa
- `idTipoCliente`: ID del tipo de cliente
- `idPlan`: ID del plan
- `idTipoPago`: ID del tipo de pago

**Campos opcionales:**
- `nombresCompletos`, `numeroIdentificacion`, `fechaNacimiento`, etc.

**Nota:** El formato de salida (HTML/PDF) se determina desde `appsettings.json` (`Certificado:FormatoSalidaPorDefecto`), no desde el request.

#### Respuesta HTML (200 OK)

```json
{
  "esExitoso": true,
  "datos": {
    "plantillasHtml": [
      "<html>...</html>",
      "<html>...</html>"
    ],
    "totalPlantillas": 2,
    "variablesReemplazadas": 16
  },
  "mensaje": "Certificado generado exitosamente"
}
```

#### Respuesta PDF (200 OK)

- **Content-Type**: `application/pdf`
- **Body**: Bytes del archivo PDF
- **Headers**: `Content-Disposition: attachment; filename="certificado_0912345678_20250129123456.pdf"`

---

## 💡 Ejemplos de Uso

### Generar Certificado en PDF

```bash
curl -X POST "http://localhost:7008/api/ventas/v1/certificado/generar" \
  -H "Content-Type: application/json" \
  -H "Accept: application/pdf" \
  -d '{
    "idEmpresa": 123,
    "idTipoCliente": 1,
    "idPlan": 169,
    "idTipoPago": 1
  }' \
  --output certificado.pdf
```

**Nota:** El formato (PDF/HTML) se determina desde `appsettings.json` (`Certificado:FormatoSalidaPorDefecto`). Por defecto es "pdf".

### Generar Certificado (formato determinado por configuración)

```bash
# El formato se determina desde appsettings.json (Certificado:FormatoSalidaPorDefecto)
# Por defecto: "pdf"
curl -X POST "http://localhost:7008/api/ventas/v1/certificado/generar" \
  -H "Content-Type: application/json" \
  -d '{
    "idEmpresa": 123,
    "idTipoCliente": 1,
    "idPlan": 169,
    "idTipoPago": 1
  }'
# Retornará PDF automáticamente
```

---

## 🏗️ Arquitectura

### Estructura del Proyecto

```
SaludSa.Ventas.Api/
├── PuntosFinales/          # Controladores (API Layer)
│   ├── Certificado/v1/
│   └── Salud/v1/
├── SaludSa.Ventas.Core/    # Lógica de negocio (Core Layer)
│   └── Certificado/
│       ├── Aplicacion/     # Casos de uso
│       └── Dominio/         # Servicios de dominio
└── SaludSa.Ventas.Infraestructura/  # Adaptadores (Infrastructure Layer)
    ├── Clientes/           # Clientes HTTP/gRPC
    └── Servicios/          # Implementaciones de servicios
```

### Dependencias

- **SaludSa.Compartido**: Servicios compartidos (PDF, logging, etc.)
- **Catalogos API**: Para obtener variables dinámicas y coberturas
- **Affinity API**: Para obtener plantillas HTML

### Patrones Implementados

- ✅ **Hexagonal Architecture** (Ports & Adapters)
- ✅ **Repository Pattern**
- ✅ **Use Case Pattern**
- ✅ **Dependency Injection**
- ✅ **DTO Pattern**

### Principios SOLID

- ✅ **Single Responsibility**: Cada clase tiene una responsabilidad única
- ✅ **Open/Closed**: Extensible sin modificar código existente
- ✅ **Liskov Substitution**: Interfaces bien definidas
- ✅ **Interface Segregation**: Interfaces específicas
- ✅ **Dependency Inversion**: Dependencias hacia abstracciones

---

## 🧪 Testing

### Archivos de Prueba

- `Certificado.Api.http`: Requests para REST Client (VS Code/Rider)
- `saludsa-ventas-api.postman_collection.json`: Colección de Postman

### Probar PDF en Postman

1. Importa la colección de Postman
2. Selecciona "Generar Certificado - Completo - PDF"
3. **IMPORTANTE**: Usa "Send and Download" (no solo "Send")
4. Abre el archivo descargado con un visor de PDF

---

## 📝 Notas Importantes

### Formato de Salida

- El formato se determina **únicamente desde la configuración**: `Certificado:FormatoSalidaPorDefecto` en `appsettings.json`
- **NO** se puede especificar `formatoSalida` en el request body
- Por defecto: "pdf" (configurado en `appsettings.json`)
- El código no tiene valores por defecto hardcodeados

### Múltiples Plantillas

- Affinity puede retornar múltiples plantillas HTML en un array
- Cada plantilla se convierte en una página separada del PDF
- Los page-breaks se agregan automáticamente

### Librería Nativa

- **Windows**: El DLL está incluido en el repositorio y se copia automáticamente
- **Linux/Mac**: Requiere instalación de wkhtmltopdf usando el gestor de paquetes

---

## 🔗 Referencias

- [Documentación de DinkToPdf](https://github.com/rdvojmoc/DinkToPdf)
- [Documentación de wkhtmltopdf](https://wkhtmltopdf.org/)
- [Configuración de Azure Key Vault](../../docs/configuracion-azure-keyvault.md)

---

**Puerto**: 7008 (HTTP) / 5008 (HTTPS)  
**Swagger**: `http://localhost:7008/swagger`  
**Health Check**: `http://localhost:7008/api/salud/v1`

