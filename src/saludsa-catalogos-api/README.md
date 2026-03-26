# 🗂️ SaludSa Catálogos API

Microservicio 100% dinámico para autenticación, consumo y caché de catálogos de Affinity.

---

## 📋 Descripción

Este microservicio implementa el patrón de **caché de catálogos** con arquitectura 100% dinámica:

1. **Autentica** en la API de Affinity usando OAuth2
2. **Consume** 13+ endpoints de catálogos (configurables en `appsettings.json`)
3. **Almacena** JSON raw en **Redis** (sin pérdida de datos)
4. **Expone endpoints** genéricos (respuestas <10ms)
5. **Sistema dinámico**: Agregar catálogos sin recompilar código

---

## 🏗️ Arquitectura

### Clean Architecture (Hexagonal)

```
SaludSa.Catalogos.Api/
├── PuntosFinales/              ← Controladores (HTTP REST)
│   ├── Catalogo/v1/
│   └── Salud/v1/
└── Program.cs

SaludSa.Catalogos.Core/
├── Dominio/
│   ├── Entidades/              ← Modelos de catálogos
│   └── Puertos/                ← Interfaces (IAffinityClientePort, ICachePort)
└── Aplicacion/
    ├── Contratos/              ← DTOs
    └── CasosDeUso/             ← Lógica de negocio

SaludSa.Catalogos.Infraestructura/
└── Adaptadores/
    ├── AffinityClienteAdapter  ← Cliente HTTP para Affinity
    └── RedisCacheAdapter       ← Adaptador de Redis
```

---

## 🚀 Sistema 100% Dinámico y Unificado

El sistema permite agregar catálogos sin recompilar código, solo modificando `appsettings.json`.

### Tipos de Catálogos

#### 1. Catálogos Base (sin parámetros)
```json
{
  "provincias": {
    "Ruta": "/catalogues/province",
    "Precargable": true
  }
}
```

#### 2. Catálogos Dependientes (con precarga automática)
```json
{
  "ciudades": {
    "Ruta": "/catalogues/city",
    "Precargable": true,
    "UsarDataDe": "provincias",
    "ExtraerPropiedad": "id",
    "EnviarComo": "id"
  }
}
```

**Propiedades:**
- `UsarDataDe`: Catálogo del cual obtener los valores para precargar
- `ExtraerPropiedad`: Campo a extraer del catálogo origen
- `EnviarComo`: Nombre del query parameter al llamar a Affinity

#### 3. Catálogos On-Demand (no precargados)
```json
{
  "ventas": {
    "Ruta": "/sales/all",
    "Precargable": false
  }
}
```

### Uso Consistente desde Frontend

**Todos los catálogos se llaman igual (query params):**

```javascript
// Sin parámetros
fetch('/api/catalogos/v1/catalogo/provincias')

// Con un parámetro
fetch('/api/catalogos/v1/catalogo/ciudades?idProvincia=3')

// Con múltiples parámetros
fetch('/api/catalogos/v1/catalogo/ventas?idSponsor=9&StartDate=2025-01-01&EndDate=2025-12-31')
```

**Ventajas:**
- Agregar catálogos sin recompilar código
- CERO pérdida de datos (JSON raw)
- Uso consistente desde frontend
- Nomenclatura clara en español

---

## ✅ Lo que se Implementó

### 1️⃣ **Autenticación OAuth2 con Affinity**
- Endpoint de autenticación: `POST /user/authenticate`
- Credenciales: `Affinity2` / `ZZ&Uh+q8AK_dPU`
- Manejo automático de tokens (guarda y reutiliza)
- Reautenticación automática si el token expira (401)

### 2️⃣ **Cliente HTTP para Consumir Catálogos**
Implementado en `AffinityClienteAdapter` con soporte para:
- ✅ Provincias (`/catalogues/province`)
- ✅ Ciudades por provincia (`/catalogues/city?province_id={id}`)
- ✅ Géneros (`/catalogues/gender`)
- ✅ Tipos de identificación (`/catalogues/typeIdentification`)
- ✅ Estructuras PYMES (`/catalogues/structurePymes`)
- ✅ Partes PYMES (`/catalogues/partPymes`)
- ✅ Materiales PYMES (`/catalogues/materialPymes`)
- ✅ Aceptaciones PYMES (`/catalogues/acceptancePymes`)
- ✅ Tipos de cuenta (`/catalogues/accountTypeCategories`)
- ✅ Periodicidades de pago (`/catalogues/paymentPeriodicity`)
- ✅ Planes por sponsor (`/planProduct/all?sponsor_id={id}`)
- ✅ Empresas (`/companies`)
- ✅ Zonificación por empresa (`/companies/zoning?company_id={id}`)

### 3️⃣ **Caché en Redis**
Implementado en `RedisCacheAdapter` con:
- Serialización JSON automática
- Tiempos de expiración configurables:
  - **24 horas** para catálogos estáticos
  - **1 hora** para planes (precios cambian frecuentemente)
- Operaciones: `ObtenerAsync`, `GuardarAsync`, `ExisteAsync`, `EliminarAsync`

### 4️⃣ **Caso de Uso: Precarga de Catálogos**
`PrecargarCatalogosCasoDeUso`:
- Autentica en Affinity
- Consume todos los catálogos en paralelo
- Almacena en Redis con claves estructuradas (`affinity:catalogos:{nombre}`)
- Retorna resumen de éxito/errores

### 5️⃣ **Endpoint REST Unificado**

Todos los catálogos se consultan mediante un endpoint genérico:

```http
GET /api/catalogos/v1/catalogo/{tipoCatalogo}?{parametros}
```

**Ejemplos:**
- `GET /api/catalogos/v1/catalogo/provincias`
- `GET /api/catalogos/v1/catalogo/ciudades?idProvincia=3`
- `GET /api/catalogos/v1/catalogo/planes?idSponsor=9`
- `GET /api/catalogos/v1/catalogo/ventas?idSponsor=9&StartDate=2025-01-01`

**Endpoints de Salud:**
| Endpoint | Método | Descripción |
|----------|--------|-------------|
| `/api/salud/v1` | GET | Health check (Liveness) |
| `/api/salud/v1/ready` | GET | Readiness check (oculto de Swagger, solo K8s/Azure) |

### 6️⃣ **Logging y Auditoría**
- Integrado con `SaludSa.Compartido`
- Usa `ILoggerPort` para logs operacionales
- Publica eventos a Azure Event Grid
- Logs automáticos en cada operación
- Códigos de error estandarizados (ver `CODIGOS-ERROR-AUDITORIA.md`)

### 7️⃣ **Códigos de Error Alineados**
Respuestas de error con formato `RespuestaError`:

| Código HTTP | Código de Error | Descripción |
|-------------|-----------------|-------------|
| 400 | `CATALOGO_NO_CONFIGURADO` | Catálogo no existe en `appsettings.json` |
| 404 | `CATALOGO_NO_ENCONTRADO` | Catálogo no está en caché ni disponible en Affinity |
| 500 | `ERROR_DESERIALIZACION` | Error al procesar datos de Redis |
| 500 | `ERROR_AFFINITY` | Error al consultar Affinity API |
| 500 | `ERROR_INTERNO` | Error inesperado (incluye `idTraza`) |

**Nota:** Ya no hay validación de parámetros requeridos. Si un catálogo no está en caché, se obtiene automáticamente desde Affinity.

**Ver documentación completa:** `src/saludsa-catalogos-api/CODIGOS-ERROR-AUDITORIA.md`

---

## 🚀 Cómo Probarlo

### **Requisitos Previos**

1. **.NET 10.0 SDK** instalado
2. **Redis** corriendo (local o Docker)
3. Acceso a la API de Affinity (ya configurada)

### **Paso 1: Iniciar Redis**

#### Opción A: Docker (Recomendado)
```bash
docker run -d --name redis-catalogos -p 6379:6379 redis:latest
```

#### Opción B: Redis local
Si tienes Redis instalado localmente, solo asegúrate de que esté corriendo en `localhost:6379`

### **Paso 2: Compilar el Proyecto**

```bash
cd src/saludsa-catalogos-api
dotnet build SaludSa.Catalogos.Api.sln
```

**Resultado esperado:** "Compilación correcto"

### **Paso 3: Ejecutar la API**

```bash
cd SaludSa.Catalogos.Api
dotnet run
```

**Resultado esperado:**
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: http://localhost:5013
info: Microsoft.Hosting.Lifetime[0]
      Application started.
```

### **Paso 4: Verificar Health Check**

```bash
curl http://localhost:5013/api/salud/v1
```

**Respuesta esperada:**
```json
{
  "servicio": "SaludSa.Catalogos.Api",
  "estado": "saludable",
  "fecha": "2025-12-12T...",
  "version": "1.0.0"
}
```

### **Paso 5: Precargar Catálogos** ⭐ **Este es el endpoint principal**

```bash
curl -X POST "http://localhost:5013/api/catalogos/v1/precargar?idSponsor=9&idEmpresa=9"
```

**Respuesta esperada:**
```json
{
  "exitoso": true,
  "catalogosActualizados": 12,
  "catalogosActualizadosLista": [
    "provincias",
    "generos",
    "tiposIdentificacion",
    "estructurasPyme",
    "partesPyme",
    "materialesPyme",
    "aceptacionesPyme",
    "tiposCuenta",
    "periodicidadesPago",
    "empresas",
    "zonificacion:empresa:9",
    "planes:sponsor:9"
  ],
  "errores": [],
  "fechaPrecarga": "2025-12-12T..."
}
```

**¿Qué hace este endpoint?**
1. Autentica en Affinity con las credenciales configuradas
2. Consume los 14 catálogos de la API externa
3. Almacena cada uno en Redis con su tiempo de expiración
4. Retorna un resumen de qué se cargó y si hubo errores

**⏱️ Tiempo esperado:** 3-5 segundos (solo la primera vez)

### **Paso 6: Leer Catálogos desde el Caché**

Ahora los catálogos están en Redis y se pueden obtener en <10ms:

```bash
# Provincias
curl http://localhost:5013/api/catalogos/v1/provincias

# Géneros
curl http://localhost:5013/api/catalogos/v1/generos

# Planes del sponsor 9
curl http://localhost:5013/api/catalogos/v1/planes/9
```

**Respuesta esperada:**
```json
{
  "encontrado": true,
  "datos": [
    {
      "id": 1,
      "name": "AZUAY",
      "code": "AZU"
    },
    ...
  ],
  "fechaCache": "2025-12-12T..."
}
```

---

## 🧪 Testing con archivo .http

El proyecto incluye `Catalogos.Api.http` con todos los endpoints:

1. Abre el archivo en Visual Studio / Rider / VS Code (con extensión REST Client)
2. Click en "Send Request" junto a cada endpoint
3. Verifica las respuestas

---

## ⚙️ Configuración

### **appsettings.json**

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379"
  },
  "Affinity": {
    "BaseUrl": "https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api",
    "Username": "Affinity2",
    "Password": "ZZ&Uh+q8AK_dPU"
  },
  "Auditoria": {
    "ServicioOrigen": "SaludSa.Catalogos.Api"
  }
}
```

**Para producción:**
- Cambiar la conexión de Redis a un servidor remoto
- Almacenar credenciales de Affinity en Azure Key Vault
- Configurar Event Grid para logging/auditoría

---

## 🔑 Estructura de Claves en Redis

| Clave | Ejemplo | Expiración |
|-------|---------|------------|
| `affinity:catalogos:provincias` | Lista de provincias | 24h |
| `affinity:catalogos:generos` | Lista de géneros | 24h |
| `affinity:catalogos:ciudades:{id}` | `affinity:catalogos:ciudades:1` | 24h |
| `affinity:catalogos:planes:{id}` | `affinity:catalogos:planes:9` | 1h |
| `affinity:catalogos:zonificacion:{id}` | `affinity:catalogos:zonificacion:9` | 24h |

---

## 🐛 Troubleshooting

### ❌ Error: "Could not connect to Redis"
**Solución:** Iniciar Redis con Docker:
```bash
docker run -d --name redis-catalogos -p 6379:6379 redis:latest
```

### ❌ Error al autenticar en Affinity
**Causa posible:** Credenciales incorrectas o API de Affinity no disponible  
**Solución:** Verificar que la URL y credenciales en `appsettings.json` sean correctas

### ❌ Catálogo retorna `"encontrado": false`
**Causa:** El caché está vacío  
**Solución:** Ejecutar primero `POST /api/catalogos/v1/precargar`

### ❌ Puerto 5013 ya en uso
**Solución:** Cambiar el puerto en `launchSettings.json` o detener el proceso que lo está usando

---

## 📊 Flujo Completo

```
Usuario → Módulo de Ventas
              │
              ▼
         ┌────────────────────┐
         │ Catalogos API      │
         │ (Este servicio)    │
         └────────┬───────────┘
                  │
     ┌────────────┼────────────┐
     ▼            ▼            ▼
┌─────────┐  ┌─────────┐  ┌──────────┐
│ Redis   │  │ Affinity│  │ Event    │
│ (caché) │  │ API     │  │ Grid     │
└─────────┘  └─────────┘  └──────────┘
   <10ms       300-500ms     Logs
```

1. **Primera ejecución:** API verifica Redis → Vacío → Precarga automática (1-2 min) → Swagger disponible
2. **Reinicios:** API verifica Redis → Con datos → Inicia inmediatamente (<1s)
3. **Consultas:** API lee de Redis directamente (<10ms)
4. **Refresh:** Automático cada 24h en background (sin afectar usuarios)
5. **Manual:** Llamar `POST /precargar` cuando se necesite actualizar forzosamente

---

## 🎯 Siguientes Pasos

Para integrar con el **Módulo de Ventas**:

1. **Desde tu frontend/backend de ventas:**
   ```javascript
   // Obtener provincias
   const response = await fetch('http://localhost:5013/api/catalogos/v1/provincias');
   const { datos } = await response.json();
   ```

2. **✅ Precarga automática configurada:**
   - ✅ Ya implementado con verificación condicional de Redis
   - ✅ Lock distribuido para ambientes con múltiples pods
   - ✅ Renovación automática cada 24h en background
   - Ver: `docs/guia-precarga-readiness.md`

3. **Agregar endpoints para catálogos faltantes** (si es necesario):
   - Giros de negocio por código de industria
   - Direcciones de bienes asegurados

---

## 📝 Documentación Técnica

### **📚 Guías Disponibles**

- 📘 **[Configuración de Catálogos Multi-Parámetro](../../docs/configuracion-catalogos-multi-parametro.md)**
  - Sistema 100% dinámico para catálogos con 0, 1 o N parámetros
  - Ejemplos prácticos con 2, 3, 4, 5+ parámetros
  - Cálculo de combinaciones y consideraciones de rendimiento
  - Troubleshooting y mejores prácticas

- 📗 **[Ejemplos de Consultas](../../docs/ejemplos-consultas-catalogos.md)**
  - Casos de uso reales con Postman
  - Respuestas esperadas
  - Códigos de error

- 📙 **[Guía de Instalación](../../docs/guia-instalacion-catalogos-api.md)**
  - Setup completo paso a paso
  - Configuración de Redis
  - Configuración de Azure Key Vault

### **Patrones Implementados**
- ✅ Clean Architecture (Hexagonal)
- ✅ Ports & Adapters
- ✅ Repository Pattern (para caché)
- ✅ Dependency Injection
- ✅ DTO Pattern
- ✅ Use Case Pattern

### **Principios SOLID**
- ✅ Single Responsibility
- ✅ Open/Closed
- ✅ Liskov Substitution
- ✅ Interface Segregation
- ✅ Dependency Inversion

---

## 📞 Contacto

- **Puerto:** 5013 (HTTP) / 7013 (HTTPS)
- **Swagger:** `http://localhost:5013/swagger`
- **Health:** `http://localhost:5013/api/salud/v1`

---

**Creado:** 12 de Diciembre de 2025  
**Versión:** 1.0.0


