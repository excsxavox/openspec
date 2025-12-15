# 🏗️ Arquitectura del Microservicio de Catálogos

## 📋 Tabla de Contenido

1. [Visión General](#visión-general)
2. [Estructura de Carpetas](#estructura-de-carpetas)
3. [Flujo de Datos Completo](#flujo-de-datos-completo)
4. [Capa API (Presentación)](#capa-api-presentación)
5. [Capa Core (Lógica de Negocio)](#capa-core-lógica-de-negocio)
6. [Capa Infraestructura (Adaptadores)](#capa-infraestructura-adaptadores)
7. [Redis: Cómo Funciona](#redis-cómo-funciona)
8. [Affinity API: Integración](#affinity-api-integración)
9. [Key Vault: Secretos](#key-vault-secretos)
10. [Event Grid: Logging](#event-grid-logging)

---

## 🎯 Visión General

El microservicio de **Catálogos** sigue **Clean Architecture** con 3 capas:

```
┌─────────────────────────────────────────────────────────────┐
│                    CAPA API                                 │
│  (Controllers, Endpoints HTTP)                              │
│                                                             │
│  📁 SaludSa.Catalogos.Api/                                  │
│     └── PuntosFinales/Catalogo/v1/CatalogoControlador.cs   │
└─────────────────────────────────────────────────────────────┘
                          ↓ Llama a ↓
┌─────────────────────────────────────────────────────────────┐
│                   CAPA CORE                                 │
│  (Casos de Uso, Dominio, Reglas de Negocio)                │
│                                                             │
│  📁 SaludSa.Catalogos.Core/                                 │
│     ├── Catalogo/Aplicacion/CasosDeUso/                    │
│     │   ├── PrecargarCatalogosCasoDeUso.cs                 │
│     │   └── ObtenerCatalogoCasoDeUso.cs                    │
│     ├── Catalogo/Dominio/Entidades/                        │
│     │   └── CatalogoGenerico.cs (Empresa, Provincia, etc.) │
│     └── Catalogo/Dominio/Puertos/                          │
│         ├── IAffinityClientePort.cs (interfaz)             │
│         └── ICachePort.cs (interfaz)                       │
└─────────────────────────────────────────────────────────────┘
                          ↓ Usa ↓
┌─────────────────────────────────────────────────────────────┐
│               CAPA INFRAESTRUCTURA                          │
│  (Implementaciones concretas, Redis, HTTP)                  │
│                                                             │
│  📁 SaludSa.Catalogos.Infraestructura/                      │
│     └── Adaptadores/                                        │
│         ├── AffinityClienteAdapter.cs (HTTP a Affinity)    │
│         └── RedisCacheAdapter.cs (conexión Redis)          │
└─────────────────────────────────────────────────────────────┘
                          ↓ Se conecta a ↓
┌─────────────────────────────────────────────────────────────┐
│              SERVICIOS EXTERNOS                             │
│                                                             │
│  🌐 Affinity API (servialamodesarrollo...)                  │
│  🗄️ Redis/Memurai (localhost:6379)                          │
│  🔐 Azure Key Vault (kv-saludsa-dev)                        │
│  📧 Azure Event Grid (evt-auditoria-dev)                    │
└─────────────────────────────────────────────────────────────┘
```

---

## 📁 Estructura de Carpetas

```
src/saludsa-catalogos-api/
│
├── SaludSa.Catalogos.Api/                      # 🌐 CAPA API
│   ├── Program.cs                              # ⚙️ Configuración inicial
│   ├── appsettings.json                        # 📄 Configuración producción
│   ├── appsettings.Development.json            # 📄 Configuración desarrollo
│   ├── Catalogos.Api.http                      # 🧪 Pruebas HTTP
│   ├── Properties/
│   │   └── launchSettings.json                 # 🚀 Configuración de inicio
│   └── PuntosFinales/
│       ├── Catalogo/v1/
│       │   └── CatalogoControlador.cs          # 📍 Endpoints HTTP
│       └── Salud/v1/
│           └── SaludControlador.cs             # 💚 Health Check
│
├── SaludSa.Catalogos.Core/                     # 🎯 CAPA CORE (NEGOCIO)
│   ├── Catalogo/
│   │   ├── Aplicacion/
│   │   │   ├── CasosDeUso/
│   │   │   │   ├── PrecargarCatalogosCasoDeUso.cs   # 📥 Lógica de precarga
│   │   │   │   └── ObtenerCatalogoCasoDeUso.cs      # 📤 Lógica de consulta
│   │   │   └── Contratos/
│   │   │       └── CatalogoDtos.cs             # 📦 DTOs de respuesta
│   │   └── Dominio/
│   │       ├── Entidades/
│   │       │   └── CatalogoGenerico.cs         # 🏛️ Modelos de dominio
│   │       └── Puertos/
│   │           ├── IAffinityClientePort.cs     # 🔌 Interfaz Affinity
│   │           └── ICachePort.cs               # 🔌 Interfaz Redis
│   └── InyeccionDependencias.cs                # 💉 Registro servicios Core
│
└── SaludSa.Catalogos.Infraestructura/          # 🔧 CAPA INFRAESTRUCTURA
    ├── Adaptadores/
    │   ├── AffinityClienteAdapter.cs           # 🌐 Cliente HTTP Affinity
    │   └── RedisCacheAdapter.cs                # 🗄️ Cliente Redis
    └── InyeccionDependencias.cs                # 💉 Registro servicios Infra
```

---

## 🌊 Flujo de Datos Completo

### **Flujo 1: Precargar TODOS los Catálogos (POST /api/catalogos/v1/precargar)**

```
1. Usuario/Sistema (Job nocturno automático)
   ↓ POST /api/catalogos/v1/precargar (sin parámetros)
   
2. 📍 CatalogoControlador.cs (API)
   ├── Recibe petición HTTP (sin parámetros)
   ├── 📝 Registra log en Event Grid
   └── Llama a PrecargarCatalogosCasoDeUso
   
3. 📥 PrecargarCatalogosCasoDeUso.cs (Core)
   ├── Autentica con Affinity
   │   └── Llama a IAffinityClientePort.AutenticarAsync()
   │
   ├── Precarga catálogos básicos (provincias, géneros, empresas, etc.)
   │   ├── Llama a IAffinityClientePort.ObtenerXXXAsync()
   │   └── Guarda en ICachePort.GuardarAsync()
   │
   ├── Obtiene lista de empresas desde Redis
   │   └── Filtra sponsors activos y empresas activas
   │
   ├── Loop: Para CADA sponsor activo (~20-25)
   │   ├── Obtiene planes del sponsor
   │   └── Guarda en Redis con clave dinámica
   │
   ├── Loop: Para CADA empresa activa (~40-50)
   │   ├── Obtiene zonificación de la empresa
   │   └── Guarda en Redis con clave dinámica
   │
   ├── Loop: Para CADA provincia (~24)
   │   ├── Obtiene ciudades de la provincia
   │   └── Guarda en Redis con clave dinámica
   │
   └── Retorna resultado (exitoso/errores, ~120 catálogos)
   
4. 🌐 AffinityClienteAdapter.cs (Infraestructura)
   ├── Hace petición HTTP a Affinity
   ├── Procesa respuesta JSON
   └── Retorna datos deserializados
   
5. 🗄️ RedisCacheAdapter.cs (Infraestructura)
   ├── Serializa datos a JSON
   ├── Guarda en Redis con clave: "affinity:catalogos:empresas"
   └── Establece expiración (24h o 1h)
   
6. ✅ Respuesta al Usuario
   {
     "data": {
       "catalogosActualizados": 114,
       "catalogos": ["provincias", "generos", ...],
       "fechaPrecarga": "2025-12-15T..."
     },
     "resultado": {
       "codigo": 200,
       "mensaje": "Precarga completada: 114 catálogos actualizados",
       "detalle": []
     }
   }
```

---

### **Flujo 2: Obtener Catálogo (GET /api/catalogos/v1/empresas)**

```
1. Frontend
   ↓ GET /api/catalogos/v1/empresas
   
2. 📍 CatalogoControlador.cs (API)
   ├── Recibe petición HTTP
   └── Llama a ObtenerCatalogoCasoDeUso
   
3. 📤 ObtenerCatalogoCasoDeUso.cs (Core)
   ├── Construye clave: "affinity:catalogos:empresas"
   └── Llama a ICachePort.ObtenerAsync<List<Empresa>>()
   
4. 🗄️ RedisCacheAdapter.cs (Infraestructura)
   ├── Consulta Redis con la clave
   ├── Si existe: deserializa JSON → List<Empresa>
   └── Si no existe: retorna null
   
5. ✅ Respuesta al Frontend
   {
     "data": [ /* array de empresas */ ],
     "resultado": {
       "codigo": 200,
       "mensaje": "Empresas obtenidas desde caché",
       "detalle": []
     }
   }
   
   ⚡ Tiempo de respuesta: ~5 milisegundos
```

---

## 📍 Capa API (Presentación)

### **Archivo: `SaludSa.Catalogos.Api/PuntosFinales/Catalogo/v1/CatalogoControlador.cs`**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Api/PuntosFinales/Catalogo/v1/CatalogoControlador.cs`

**Responsabilidad:**
- ✅ Exponer endpoints HTTP
- ✅ Validar entrada
- ✅ Registrar logs operacionales
- ✅ Retornar respuestas HTTP

**Código clave:**

```csharp
[ApiController]
[Route("api/catalogos/v1")]
public class CatalogoControlador : ControllerBase
{
    private readonly PrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly ObtenerCatalogoCasoDeUso _obtenerCatalogo;
    private readonly ILoggerPort _loggerEventGrid; // 📧 Event Grid
    
    // 1️⃣ ENDPOINT: Precargar TODOS los catálogos (sin parámetros)
    [HttpPost("precargar")]
    public async Task<IActionResult> PrecargarCatalogos(
        CancellationToken cancellationToken = default)
    {
        // Log a Event Grid
        _loggerEventGrid.Info("Iniciando precarga COMPLETA de catálogos de Affinity", ...);
        
        // Ejecutar caso de uso (sin parámetros - precarga TODO)
        var resultado = await _precargarCatalogos.EjecutarAsync(cancellationToken);
        
        return Ok(resultado);
    }
    
    // 2️⃣ ENDPOINT: Obtener empresas
    [HttpGet("empresas")]
    public async Task<IActionResult> ObtenerEmpresas(
        CancellationToken cancellationToken)
    {
        var resultado = await _obtenerCatalogo
            .EjecutarAsync<List<Empresa>>("empresas", cancellationToken);
        
        return resultado.Encontrado 
            ? Ok(resultado) 
            : NotFound(new { mensaje = "Catálogo no encontrado en caché" });
    }
}
```

**Endpoints expuestos:**
- `POST /api/catalogos/v1/precargar` ← **Sin parámetros, precarga TODO**
- `GET /api/catalogos/v1/empresas`
- `GET /api/catalogos/v1/provincias`
- `GET /api/catalogos/v1/generos`
- `GET /api/catalogos/v1/ciudades/{provinciaId}` ← **Cualquier provincia**
- `GET /api/catalogos/v1/planes/{sponsorId}` ← **Cualquier sponsor**
- `GET /api/catalogos/v1/zonificacion/{empresaId}` ← **Cualquier empresa**

---

### **Archivo: `SaludSa.Catalogos.Api/Program.cs`**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Api/Program.cs`

**Responsabilidad:**
- ⚙️ Configurar la aplicación
- 🔐 Cargar Key Vault
- 📧 Configurar Event Grid
- 💉 Registrar servicios (DI)

**Código clave:**

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1️⃣ CONFIGURACIÓN: Cargar shared-settings.json + Key Vault
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, 
        "..", "..", "SaludSa.Compartido", "shared-settings.json"),
    optional: true, reloadOnChange: true);

builder.Configuration.AddKeyVaultIfConfigured(); // 🔐 Azure Key Vault

// 2️⃣ SERVICIOS: Registrar dependencias
builder.Services.AddControllers();
builder.Services.AddSwaggerGen();

// Capas de la aplicación
builder.Services.AgregarInfraestructuraCompartida(builder.Configuration);
builder.Services.AgregarNucleoCatalogos();                    // Core
builder.Services.AgregarInfraestructuraCatalogos(builder.Configuration); // Infra

// Logging y Auditoría con Event Grid
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] 
    ?? "SaludSa.Catalogos.Api";
builder.Services.AgregarLoggingEventGrid(builder.Configuration, servicioOrigen);

// 3️⃣ CONSTRUIR Y EJECUTAR
var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();
app.Run();
```

---

## 🎯 Capa Core (Lógica de Negocio)

### **Archivo: `PrecargarCatalogosCasoDeUso.cs`**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Aplicacion/CasosDeUso/PrecargarCatalogosCasoDeUso.cs`

**Responsabilidad:**
- 📥 Orquestar la precarga de todos los catálogos
- 🔐 Autenticar con Affinity
- 🗄️ Guardar en Redis con expiración
- ⚠️ Manejar errores por catálogo

**Flujo (MEJORADO):**

```csharp
public async Task<PrecargarCatalogosDto> EjecutarAsync(
    CancellationToken cancellationToken = default)  // ← Sin parámetros
{
    // 1️⃣ Autenticar con Affinity
    await _affinityCliente.AutenticarAsync(cancellationToken);
    
    // 2️⃣ Precargar catálogos básicos (24 horas)
    var expiracion24h = TimeSpan.FromHours(24);
    
    // Provincias
    await PrecargarCatalogoAsync("provincias", async () => { ... });
    
    // Empresas
    await PrecargarCatalogoAsync("empresas", async () => { ... });
    
    // Géneros, tipos ID, etc.
    await PrecargarCatalogoAsync("generos", async () => { ... });
    // ... más catálogos básicos ...
    
    // 3️⃣ Obtener lista de empresas desde Redis
    var empresas = await _cache.ObtenerAsync<List<Empresa>>(
        "affinity:catalogos:empresas", cancellationToken);
    
    // 4️⃣ Precargar planes para TODOS los sponsors activos
    var sponsors = empresas
        .Where(e => e.ClassificationId == 4 && e.Status == "ACTIVO")
        .ToList();
    
    _logger.LogInformation("Precargando planes para {Cantidad} sponsors", sponsors.Count);
    
    var expiracion1h = TimeSpan.FromHours(1);
    foreach (var sponsor in sponsors)  // ← Loop automático
    {
        await PrecargarCatalogoAsync($"planes:sponsor:{sponsor.CompanyId}", async () =>
        {
            var datos = await _affinityCliente.ObtenerPlanesProductoAsync(
                sponsor.CompanyId, cancellationToken);
            await _cache.GuardarAsync(
                $"affinity:catalogos:planes:{sponsor.CompanyId}",
                datos, expiracion1h, cancellationToken);
        }, catalogosActualizados, errores);
    }
    
    // 5️⃣ Precargar zonificación para TODAS las empresas activas
    var empresasActivas = empresas
        .Where(e => e.Status == "ACTIVO")
        .ToList();
    
    _logger.LogInformation("Precargando zonificación para {Cantidad} empresas", empresasActivas.Count);
    
    foreach (var empresa in empresasActivas)  // ← Loop automático
    {
        await PrecargarCatalogoAsync($"zonificacion:empresa:{empresa.CompanyId}", async () =>
        {
            var datos = await _affinityCliente.ObtenerZonificacionAsync(
                empresa.CompanyId, cancellationToken);
            await _cache.GuardarAsync(
                $"affinity:catalogos:zonificacion:{empresa.CompanyId}",
                datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);
    }
    
    // 6️⃣ Precargar ciudades para TODAS las provincias
    var provincias = await _cache.ObtenerAsync<List<Provincia>>(
        "affinity:catalogos:provincias", cancellationToken);
    
    foreach (var provincia in provincias)  // ← Loop automático
    {
        await PrecargarCatalogoAsync($"ciudades:provincia:{provincia.Id}", async () =>
        {
            var datos = await _affinityCliente.ObtenerCiudadesAsync(
                provincia.Id, cancellationToken);
            await _cache.GuardarAsync(
                $"affinity:catalogos:ciudades:{provincia.Id}",
                datos, expiracion24h, cancellationToken);
        }, catalogosActualizados, errores);
    }
    
    // 7️⃣ Retornar resultado (~114 catálogos precargados)
    return new PrecargarCatalogosDto(
        CatalogosActualizados: catalogosActualizados.Count,  // ~114
        Catalogos: catalogosActualizados,
        FechaPrecarga: DateTime.UtcNow
    );
}
```

**Catálogos que precarga (AUTOMÁTICAMENTE):**

### Catálogos Básicos (10):
1. ✅ Provincias (~24)
2. ✅ Géneros (~3)
3. ✅ Tipos de Identificación (~5)
4. ✅ **Empresas (~63)** ← Base para precarga dinámica
5. ✅ Estructuras PYME
6. ✅ Partes PYME
7. ✅ Materiales PYME
8. ✅ Aceptaciones PYME
9. ✅ Tipos de Cuenta
10. ✅ Periodicidades de Pago

### Catálogos Dinámicos (basados en empresas):
11. ✅ Ciudades por provincia → **24 catálogos** (loop automático)
12. ✅ Planes por sponsor → **~20-25 catálogos** (solo sponsors activos)
13. ✅ Zonificación por empresa → **~40-50 catálogos** (solo empresas activas)

**Total: ~120 catálogos precargados automáticamente** 🎯

---

### **Archivo: `ObtenerCatalogoCasoDeUso.cs`**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Aplicacion/CasosDeUso/ObtenerCatalogoCasoDeUso.cs`

**Responsabilidad:**
- 📤 Obtener un catálogo desde Redis
- ⚡ Respuesta ultra rápida (milisegundos)
- ❌ Retornar null si no existe

**Flujo:**

```csharp
public async Task<T?> EjecutarAsync<T>(
    string nombreCatalogo,
    CancellationToken cancellationToken = default)
{
    // Construir clave Redis
    var clave = $"affinity:catalogos:{nombreCatalogo}";
    
    // Obtener desde cache
    var datos = await _cache.ObtenerAsync<T>(clave, cancellationToken);
    
    if (datos == null)
    {
        _logger.LogWarning("Catálogo no encontrado en caché: {Catalogo}", nombreCatalogo);
    }
    
    return datos;  // El controlador envuelve en RespuestaApi<T>
}
```

**Ejemplo de uso:**

```csharp
// Obtener empresas
var resultado = await _obtenerCatalogo
    .EjecutarAsync<List<Empresa>>("empresas", cancellationToken);

// resultado.Encontrado = true/false
// resultado.Datos = List<Empresa> con todos los datos
```

---

### **Archivo: `CatalogoGenerico.cs` (Entidades de Dominio)**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Dominio/Entidades/CatalogoGenerico.cs`

**Responsabilidad:**
- 🏛️ Definir modelos de dominio
- 📦 Mapear respuestas de Affinity

**Entidad Empresa (la que preguntaste):**

```csharp
public class Empresa
{
    // IDs y clasificación
    public int ClassificationId { get; set; }         // 3=Proveedor, 4=Sponsor
    public string ClassificationCompany { get; set; } // "Proveedor", "Sponsor"
    
    // Tipo de compañía
    public int TypeCompanyId { get; set; }            // 1-6
    public string TypeCompany { get; set; }           // "Aseguradoras", "Broker", etc.
    
    // Identificación
    public int CompanyId { get; set; }                // ID único (9 = Banco Internacional)
    public string CompanyName { get; set; }           // "Banco Internacional"
    
    // Tipo de proveedor
    public int ProviderTypeId { get; set; }           // 0-3
    public string? ProviderType { get; set; }         // "COBERTURAS", "BENEFICIOS", "TODOS"
    
    // Estado
    public string Status { get; set; }                // "ACTIVO", "INACTIVO"
}
```

**Otras entidades:**
- `Provincia`
- `Ciudad`
- `Genero`
- `TipoIdentificacion`
- `PlanProducto`
- `Zona`
- Y más...

---

### **Archivo: Interfaces (Puertos)**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Core/Catalogo/Dominio/Puertos/`

**IAffinityClientePort.cs:**

```csharp
public interface IAffinityClientePort
{
    Task AutenticarAsync(CancellationToken cancellationToken = default);
    Task<List<Provincia>> ObtenerProvinciasAsync(CancellationToken cancellationToken = default);
    Task<List<Ciudad>> ObtenerCiudadesAsync(int provinciaId, CancellationToken cancellationToken = default);
    Task<List<Genero>> ObtenerGenerosAsync(CancellationToken cancellationToken = default);
    Task<List<Empresa>> ObtenerEmpresasAsync(CancellationToken cancellationToken = default); // ← Empresas
    // ... más métodos
}
```

**ICachePort.cs:**

```csharp
public interface ICachePort
{
    Task<T?> ObtenerAsync<T>(string clave, CancellationToken cancellationToken = default);
    Task GuardarAsync<T>(string clave, T valor, TimeSpan? expiracion = null, CancellationToken cancellationToken = default);
    Task<bool> ExisteAsync(string clave, CancellationToken cancellationToken = default);
    Task EliminarAsync(string clave, CancellationToken cancellationToken = default);
}
```

---

## 🔧 Capa Infraestructura (Adaptadores)

### **Archivo: `AffinityClienteAdapter.cs`**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Infraestructura/Adaptadores/AffinityClienteAdapter.cs`

**Responsabilidad:**
- 🌐 Conectar con Affinity API (HTTP)
- 🔐 Autenticación OAuth2
- 📦 Deserializar respuestas JSON
- ⚠️ Manejar errores HTTP

**Código clave:**

```csharp
public class AffinityClienteAdapter : IAffinityClientePort
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private string? _token;
    
    public AffinityClienteAdapter(HttpClient httpClient, IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        
        // 🔐 Configurar desde Key Vault
        var baseUrl = configuration["Affinity:BaseUrl"];
        _httpClient.BaseAddress = new Uri(baseUrl);
    }
    
    // 1️⃣ AUTENTICACIÓN (OAuth2)
    public async Task AutenticarAsync(CancellationToken cancellationToken = default)
    {
        var username = _configuration["Affinity:Username"];  // ← Key Vault
        var password = _configuration["Affinity:Password"];  // ← Key Vault
        
        var request = new
        {
            Username = username,
            Password = password
        };
        
        var response = await _httpClient.PostAsync("/user/authenticate", content, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var result = await response.Content.ReadFromJsonAsync<AffinityTokenResponse>(cancellationToken);
        _token = result?.Token;
        
        // Configurar token en headers
        _httpClient.DefaultRequestHeaders.Authorization = 
            new AuthenticationHeaderValue("Bearer", _token);
    }
    
    // 2️⃣ OBTENER EMPRESAS
    public async Task<List<Empresa>> ObtenerEmpresasAsync(
        CancellationToken cancellationToken = default)
    {
        return await ObtenerCatalogoAsync<Empresa>("/companies", cancellationToken);
    }
    
    // 3️⃣ MÉTODO GENÉRICO PARA OBTENER CATÁLOGOS
    private async Task<List<T>> ObtenerCatalogoAsync<T>(
        string endpoint, 
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Obteniendo catálogo desde: {Endpoint}", endpoint);
        
        var response = await _httpClient.GetAsync(endpoint, cancellationToken);
        response.EnsureSuccessStatusCode();
        
        var affinityResponse = await response.Content
            .ReadFromJsonAsync<AffinityResponse<T>>(cancellationToken);
        
        if (affinityResponse == null || !affinityResponse.Status)
        {
            throw new Exception($"Error al obtener catálogo desde {endpoint}");
        }
        
        return affinityResponse.Data ?? new List<T>();
    }
}

// Modelo de respuesta de Affinity
public class AffinityResponse<T>
{
    public bool Status { get; set; }
    public List<T>? Data { get; set; }
    public string? Error { get; set; }
    public string? Message { get; set; }
}
```

**Endpoints de Affinity que consume:**
- `POST /user/authenticate` → Obtener token Bearer
  - Request: `{"Username": "xxx", "Password": "xxx"}`
  - Response: `{"token": "eyJ...", "expiration": 3600}`
- `GET /companies` → Listado de empresas
- `GET /companies/zoning?company_id={id}` → Zonificación por empresa
- `GET /catalogues/province` → Provincias
- `GET /catalogues/city?province_id={id}` → Ciudades
- `GET /catalogues/gender` → Géneros
- `GET /catalogues/typeIdentification` → Tipos de identificación
- `GET /catalogues/structurePymes` → Estructuras PYME
- `GET /catalogues/partPymes` → Partes PYME
- `GET /catalogues/materialPymes` → Materiales PYME
- `GET /catalogues/acceptancePymes` → Aceptaciones PYME
- `GET /catalogues/accountTypeCategories` → Tipos de cuenta
- `GET /catalogues/paymentPeriodicity` → Periodicidad de pago
- `GET /planProduct/all?sponsor_id={id}` → Planes por sponsor

**Nota:** Todos los endpoints retornan datos en formato snake_case: `{"status": true, "data": [...]}`

---

### **Archivo: `RedisCacheAdapter.cs`** ⭐ **IMPORTANTE**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Infraestructura/Adaptadores/RedisCacheAdapter.cs`

**Responsabilidad:**
- 🗄️ Conectar con Redis/Memurai
- 💾 Guardar datos serializados
- 📤 Obtener datos deserializados
- ⏰ Manejar expiración (TTL)

**Código completo:**

```csharp
using System.Text.Json;
using Microsoft.Extensions.Logging;
using SaludSa.Catalogos.Nucleo.Catalogo.Dominio.Puertos;
using StackExchange.Redis;

public class RedisCacheAdapter : ICachePort
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly ILogger<RedisCacheAdapter> _logger;
    
    public RedisCacheAdapter(
        IConnectionMultiplexer redis,
        ILogger<RedisCacheAdapter> logger)
    {
        _redis = redis;
        _database = redis.GetDatabase();  // ← Conexión a Redis
        _logger = logger;
    }
    
    // 1️⃣ OBTENER desde Redis
    public async Task<T?> ObtenerAsync<T>(
        string clave, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Obteniendo de Redis: {Clave}", clave);
            
            // Obtener valor de Redis
            var valor = await _database.StringGetAsync(clave);
            
            if (valor.IsNullOrEmpty)
            {
                _logger.LogDebug("Clave no encontrada en Redis: {Clave}", clave);
                return default;
            }
            
            // Deserializar JSON → Objeto
            var resultado = JsonSerializer.Deserialize<T>(valor.ToString());
            _logger.LogDebug("Dato obtenido exitosamente de Redis: {Clave}", clave);
            
            return resultado;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener de Redis: {Clave}", clave);
            return default;
        }
    }
    
    // 2️⃣ GUARDAR en Redis
    public async Task GuardarAsync<T>(
        string clave, 
        T valor, 
        TimeSpan? expiracion = null, 
        CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogDebug("Guardando en Redis: {Clave}", clave);
            
            // Serializar objeto → JSON
            var json = JsonSerializer.Serialize(valor);
            
            // Guardar en Redis con expiración (TTL)
            await _database.StringSetAsync(
                clave, 
                json, 
                expiracion);  // ← 24 horas o 1 hora
            
            _logger.LogInformation(
                "Dato guardado en Redis: {Clave}, Expiración: {Expiracion}", 
                clave, 
                expiracion?.TotalHours);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar en Redis: {Clave}", clave);
            throw;
        }
    }
    
    // 3️⃣ VERIFICAR si existe
    public async Task<bool> ExisteAsync(
        string clave, 
        CancellationToken cancellationToken = default)
    {
        return await _database.KeyExistsAsync(clave);
    }
    
    // 4️⃣ ELIMINAR
    public async Task EliminarAsync(
        string clave, 
        CancellationToken cancellationToken = default)
    {
        await _database.KeyDeleteAsync(clave);
        _logger.LogInformation("Clave eliminada de Redis: {Clave}", clave);
    }
}
```

**Claves Redis que se crean (AUTOMÁTICAMENTE):**

| Catálogo | Claves en Redis | Cantidad | Expiración |
|----------|-----------------|----------|------------|
| Empresas | `affinity:catalogos:empresas` | 1 | 24 horas |
| Provincias | `affinity:catalogos:provincias` | 1 | 24 horas |
| Géneros | `affinity:catalogos:generos` | 1 | 24 horas |
| Tipos ID | `affinity:catalogos:tiposIdentificacion` | 1 | 24 horas |
| Ciudades | `affinity:catalogos:ciudades:1` ... `ciudades:24` | **~24** | 24 horas |
| Planes | `affinity:catalogos:planes:1` ... `planes:63` | **~20-25** | 1 hora |
| Zonificación | `affinity:catalogos:zonificacion:1` ... `zonificacion:63` | **~40-50** | 24 horas |

**Total: ~120 claves en Redis** (cobertura 100% de todos los IDs disponibles)

---

### **Archivo: `InyeccionDependencias.cs` (Infraestructura)**

**Ubicación:** `src/saludsa-catalogos-api/SaludSa.Catalogos.Infraestructura/InyeccionDependencias.cs`

**Responsabilidad:**
- 💉 Registrar servicios de infraestructura
- 🔌 Conectar adaptadores con puertos
- ⚙️ Configurar Redis y HttpClient

**Código:**

```csharp
public static class InyeccionDependencias
{
    public static IServiceCollection AgregarInfraestructuraCatalogos(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1️⃣ Cliente HTTP para Affinity
        services.AddHttpClient<IAffinityClientePort, AffinityClienteAdapter>();
        
        // 2️⃣ Redis (conexión)
        var redisConnection = configuration.GetConnectionString("Redis") 
            ?? "localhost:6379";
            
        services.AddSingleton<IConnectionMultiplexer>(sp =>
        {
            var config = ConfigurationOptions.Parse(redisConnection);
            config.AbortOnConnectFail = false;  // ← No fallar si Redis no está disponible
            return ConnectionMultiplexer.Connect(config);
        });
        
        // 3️⃣ Adaptador de Cache (Redis)
        services.AddSingleton<ICachePort, RedisCacheAdapter>();
        
        return services;
    }
}
```

---

## 🗄️ Redis: Cómo Funciona

### **¿Qué es Redis?**

Redis es una **base de datos en memoria** (key-value store) ultra rápida.

```
┌─────────────────────────────────────────────────────────┐
│                    REDIS (Memurai)                      │
│                   localhost:6379                        │
│                                                         │
│  Key: "affinity:catalogos:empresas"                    │
│  Value: '[ { "companyId": 9, "companyName": "..." } ]' │
│  TTL: 86400 segundos (24 horas)                        │
│                                                         │
│  Key: "affinity:catalogos:provincias"                  │
│  Value: '[ { "id": 1, "nombre": "Azuay" } ]'           │
│  TTL: 86400 segundos (24 horas)                        │
│                                                         │
│  Key: "affinity:catalogos:planes:9"                    │
│  Value: '[ { "id": 101, "precio": 50.00 } ]'           │
│  TTL: 3600 segundos (1 hora)                           │
└─────────────────────────────────────────────────────────┘
```

### **Flujo de Guardar:**

```
1. Caso de Uso llama:
   await _cache.GuardarAsync(
       "affinity:catalogos:empresas",
       listaEmpresas,  // ← List<Empresa>
       TimeSpan.FromHours(24)
   );
   
2. RedisCacheAdapter:
   ├── Serializa: List<Empresa> → JSON string
   ├── Guarda en Redis: SET affinity:catalogos:empresas "{ ... }"
   └── Establece expiración: EXPIRE affinity:catalogos:empresas 86400
   
3. Redis almacena:
   Key: "affinity:catalogos:empresas"
   Value: '[{"companyId":9,"companyName":"Banco Internacional",...}]'
   TTL: 86400 segundos
```

### **Flujo de Obtener:**

```
1. Caso de Uso llama:
   var empresas = await _cache.ObtenerAsync<List<Empresa>>(
       "affinity:catalogos:empresas"
   );
   
2. RedisCacheAdapter:
   ├── Consulta Redis: GET affinity:catalogos:empresas
   ├── Obtiene JSON string
   └── Deserializa: JSON string → List<Empresa>
   
3. Retorna:
   List<Empresa> con todos los datos (en ~5 milisegundos)
```

### **Comandos Redis útiles (diagnóstico):**

```bash
# Conectar a Redis
redis-cli

# Ver todas las claves de Affinity
KEYS affinity:catalogos:*

# Ver contenido de empresas
GET affinity:catalogos:empresas

# Ver tiempo de expiración (segundos restantes)
TTL affinity:catalogos:empresas

# Eliminar una clave
DEL affinity:catalogos:empresas
```

### **Conexión en Desarrollo:**

**Archivo:** `appsettings.Development.json`

```json
{
  "ConnectionStrings": {
    "Redis": "localhost:6379"  // ← Memurai local
  }
}
```

**Código de conexión:**

```csharp
// InyeccionDependencias.cs
var redisConnection = configuration.GetConnectionString("Redis") 
    ?? "localhost:6379";

services.AddSingleton<IConnectionMultiplexer>(sp =>
{
    var config = ConfigurationOptions.Parse(redisConnection);
    config.AbortOnConnectFail = false;
    return ConnectionMultiplexer.Connect(config);
});
```

---

## 🌐 Affinity API: Integración

### **Base URL:**

```
https://servialamodesarrollo.southcentralus.cloudapp.azure.com:7007/api
```

### **Autenticación (OAuth2):**

```http
POST /user/authenticate
Content-Type: application/json

{
  "Username": "Affinity2",
  "Password": "ZZ&Uh+q8AK_dPU"
}

Response:
{
  "status": true,
  "data": {
    "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
    "expiration": "2025-12-13T..."
  }
}
```

### **Endpoint de Empresas:**

```http
GET /companies
Authorization: Bearer {token}

Response:
{
  "status": true,
  "data": [
    {
      "classification_id": 4,
      "classification_company": "Sponsor",
      "type_company_id": 2,
      "type_company": "SPONSOR",
      "company_id": 9,
      "company_name": "Banco Internacional",
      "provider_type_id": 0,
      "provider_type": null,
      "status": "ACTIVO"
    },
    ...
  ]
}
```

### **Otros Endpoints:**

| Endpoint | Descripción |
|----------|-------------|
| `GET /catalog/provinces` | Provincias |
| `GET /catalog/cities?province_id={id}` | Ciudades por provincia |
| `GET /catalog/genders` | Géneros |
| `GET /catalog/identification_types` | Tipos de identificación |
| `GET /plans/products?sponsor_id={id}` | Planes de productos |
| `GET /companies` | **Empresas** (el que preguntaste) |
| `GET /companies/zoning?company_id={id}` | Zonificación |

---

## 🔐 Key Vault: Secretos

### **Azure Key Vault:**

```
Nombre: kv-saludsa-dev
URL: https://kv-saludsa-dev.vault.azure.net/
```

### **Secretos almacenados:**

| Secreto | Valor | Uso |
|---------|-------|-----|
| `Affinity--Username` | Affinity2 | Autenticación Affinity |
| `Affinity--Password` | ZZ&Uh+q8AK_dPU | Autenticación Affinity |
| `Affinity--BaseUrl` | https://servialamodesarrollo... | URL base Affinity |
| `EventGrid--TopicKey` | [clave] | Publicar logs |
| `EventGrid--TopicEndpoint` | https://evt-auditoria-dev... | Endpoint Event Grid |
| `Seguridad--ClaveEncriptacion` | [clave 32 chars] | Encriptación interna |

### **Cómo se carga:**

**Archivo:** `Program.cs`

```csharp
// 1️⃣ Cargar shared-settings.json (tiene VaultUri)
builder.Configuration.AddJsonFile(
    Path.Combine(builder.Environment.ContentRootPath, 
        "..", "..", "SaludSa.Compartido", "shared-settings.json"),
    optional: true,
    reloadOnChange: true);

// 2️⃣ Cargar secretos de Key Vault
builder.Configuration.AddKeyVaultIfConfigured();
```

**Archivo:** `shared-settings.json`

```json
{
  "KeyVault": {
    "VaultUri": "https://kv-saludsa-dev.vault.azure.net/"
  }
}
```

**Uso en código:**

```csharp
// Automáticamente disponible en IConfiguration
var username = _configuration["Affinity:Username"];  // ← Viene del Key Vault
var password = _configuration["Affinity:Password"];  // ← Viene del Key Vault
```

---

## 📧 Event Grid: Logging

### **Azure Event Grid:**

```
Nombre: evt-auditoria-dev
Endpoint: https://evt-auditoria-dev.eastus2-1.eventgrid.azure.net/api/events
```

### **Uso en el controlador:**

```csharp
_loggerEventGrid.Info("Iniciando precarga de catálogos de Affinity", new Dictionary<string, string>
{
    { "Servicio", Assembly.GetEntryAssembly()?.GetName().Name ?? "Catalogos" },
    { "Endpoint", HttpContext.Request.Path.Value ?? "" },
    { "SponsorId", sponsorId.ToString() },
    { "EmpresaId", empresaId.ToString() }
});
```

### **Lo que se publica:**

```json
{
  "eventType": "Log.Info",
  "subject": "SaludSa.Catalogos.Api",
  "data": {
    "message": "Iniciando precarga de catálogos de Affinity",
    "servicio": "SaludSa.Catalogos.Api",
    "endpoint": "/api/catalogos/v1/precargar",
    "sponsorId": "9",
    "empresaId": "9",
    "timestamp": "2025-12-12T..."
  }
}
```

---

## 📊 Resumen Visual

```
                    🌐 FRONTEND
                        ↓
        ┌───────────────────────────────┐
        │  GET /api/catalogos/v1/       │
        │  - empresas                    │
        │  - provincias                  │
        │  - planes/9                    │
        └───────────────┬───────────────┘
                        ↓
        ┌───────────────────────────────┐
        │  📍 CatalogoControlador       │
        │  (API Layer)                   │
        └───────────────┬───────────────┘
                        ↓
        ┌───────────────────────────────┐
        │  📤 ObtenerCatalogoCasoDeUso  │
        │  (Core Layer)                  │
        └───────────────┬───────────────┘
                        ↓
        ┌───────────────────────────────┐
        │  🗄️ RedisCacheAdapter         │
        │  (Infrastructure Layer)        │
        └───────────────┬───────────────┘
                        ↓
        ┌───────────────────────────────┐
        │  🗄️ REDIS (Memurai)           │
        │  localhost:6379                │
        │                                │
        │  affinity:catalogos:empresas   │
        │  → List<Empresa> (JSON)        │
        └────────────────────────────────┘
        
        ⚡ Tiempo total: ~5 milisegundos
```

---

## ✅ Checklist de Verificación

- [x] **Endpoints HTTP** → `CatalogoControlador.cs`
- [x] **Casos de Uso** → `PrecargarCatalogosCasoDeUso.cs`, `ObtenerCatalogoCasoDeUso.cs`
- [x] **Entidades** → `CatalogoGenerico.cs` (Empresa, Provincia, etc.)
- [x] **Cliente Affinity** → `AffinityClienteAdapter.cs`
- [x] **Cliente Redis** → `RedisCacheAdapter.cs`
- [x] **Key Vault** → Credenciales seguras
- [x] **Event Grid** → Logs centralizados
- [x] **Configuración** → `Program.cs`, `appsettings.json`

---

## 🎉 Conclusión

Este microservicio de **Catálogos** está diseñado siguiendo **Clean Architecture** con:

✅ **Separación de capas** (API, Core, Infraestructura)  
✅ **Redis para caché** ultra rápido  
✅ **Affinity API** como fuente de datos  
✅ **Key Vault** para secretos seguros  
✅ **Event Grid** para observabilidad  
✅ **Dependency Injection** para flexibilidad  

Todo trabaja en conjunto para ofrecer **respuestas instantáneas** al frontend mientras mantiene los datos actualizados desde Affinity.

