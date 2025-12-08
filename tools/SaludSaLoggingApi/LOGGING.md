# Guía de Implementación de Logging

Este documento explica cómo funciona el sistema de logging implementado usando Azure Event Grid.

## Arquitectura

```
Microservicio → Event Grid Topic → Azure Function → Application Insights + Table Storage
```

### Flujo de Logging

1. **Microservicio** genera log usando `ILoggerPort` (del NuGet)
2. **EventGridLoggerAdapter** publica evento a Event Grid (asíncrono, no bloquea)
3. **Event Grid** valida y enruta a la suscripción
4. **Azure Function** recibe, procesa y envía a Application Insights y Table Storage
5. **Application Insights** almacena logs para búsquedas y análisis
6. **Table Storage** almacena logs de forma persistente (obligatorio)

## Componentes Implementados

### 1. NuGet Package: `SaludSaLoggingApi`

**Todos los componentes de logging están en el paquete NuGet `SaludSaLoggingApi` para ser reutilizables por todos los microservicios.**

#### 1.1. Abstracciones (`SaludSaLoggingApi.Abstractions`)

- `ILoggerPort`: Interfaz que define los métodos de logging
  - `Info(string message)`: Registra un mensaje de información
  - `Info(string message, Dictionary<string, string>? propiedades)`: Registra información con propiedades adicionales
  - `Error(string message, Exception? ex = null)`: Registra un error
  - `Error(string message, Exception? ex, Dictionary<string, string>? propiedades)`: Registra error con propiedades
  - `Warning(string message, Dictionary<string, string>? propiedades = null)`: Registra una advertencia
  - `Debug(string message, Dictionary<string, string>? propiedades = null)`: Registra un mensaje de depuración

- `LogEvento`: Modelo de datos para eventos de logging
  - `TipoEvento`: "log.operacional"
  - `ServicioOrigen`: Nombre del microservicio
  - `CorrelacionId`: ID de correlación
  - `FechaEvento`: Timestamp UTC
  - `Nivel`: "INFO", "ERROR", "WARNING", "DEBUG"
  - `Mensaje`: Mensaje del log
  - `Excepcion`: Mensaje de excepción (si aplica)
  - `StackTrace`: Stack trace (si aplica)
  - `Propiedades`: Diccionario con propiedades adicionales
  - `Usuario`: Usuario relacionado
  - `IpCliente`: IP del cliente

#### 1.2. Implementación Event Grid (`SaludSaLoggingApi.EventGrid`)

- `EventGridLoggerAdapter`: Implementa `ILoggerPort`
  - Publica eventos a Event Grid usando `EventGridPublisherClient`
  - Completa automáticamente campos comunes (correlacionId, usuario, IP) desde HttpContext
  - Ejecución asíncrona (fire-and-forget) que no bloquea la aplicación
  - Genera eventos tipo `log.operacional`

- `LoggingInterceptor`: Interceptor de EF Core que hereda de `SaveChangesInterceptor` (opcional)
  - Captura automáticamente operaciones de base de datos
  - Genera logs automáticos:
    - DEBUG antes de SaveChanges: "Operación pendiente: {accion} en {entidad}"
    - INFO después de éxito: "Operación exitosa: {cantidad} entidades afectadas"
    - ERROR si falla: "Operación fallida: {mensaje de error}"

- `ServiceCollectionExtensions`: Métodos de extensión para configuración
  - `AddEventGridLogging(IConfiguration, string servicioOrigen)`: Configura todo el sistema de logging
  - `AddEventGridLogging(EventGridPublisherClient, string servicioOrigen)`: Configuración con cliente existente

## Configuración

### 1. Instalar el NuGet Package

```bash
dotnet add package SaludSaLoggingApi --version 1.0.0 --source C:\Users\julio.pazmino\packages
```

O agregar en el `.csproj`:

```xml
<ItemGroup>
  <PackageReference Include="SaludSaLoggingApi" Version="1.0.0" />
</ItemGroup>
```

### 2. appsettings.json

```json
{
  "Logging": {
    "EventGrid": {
      "TopicEndpoint": "https://evt-auditoria-dev.{region}.eventgrid.azure.net/api/events",
      "TopicKey": "<<OBTENER-DESDE-PORTAL-AZURE>>"
    }
  },
  "EventGrid": {
    "TopicEndpoint": "https://evt-auditoria-dev.{region}.eventgrid.azure.net/api/events",
    "TopicKey": "<<OBTENER-DESDE-PORTAL-AZURE>>"
  }
}
```

**Nota:** Si no configuras `Logging:EventGrid`, el sistema usa `EventGrid` como fallback (comparte el mismo Topic que auditoría). Esto permite usar un solo Event Grid Topic para ambos sistemas.

### 3. Configuración en Program.cs

```csharp
using SaludSa.LoggingApi.EventGrid;

var builder = WebApplication.CreateBuilder(args);
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSaUsuariosApi";

// Configurar logging con Event Grid (método de extensión del NuGet)
builder.Services.AddEventGridLogging(builder.Configuration, servicioOrigen);

// Configurar EF Core con interceptor de logging (opcional)
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseSqlServer(connectionString);
    
    // Agregar interceptor de logging (del NuGet)
    var logger = sp.GetService<ILoggerPort>();
    var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
    options.AddInterceptors(new LoggingInterceptor(logger, httpContextAccessor, servicioOrigen));
});
```

## Uso

### Logging Manual en Código

```csharp
using SaludSa.LoggingApi.Abstractions;

public class CreateUserUseCase
{
    private readonly ILoggerPort _logger;
    
    public CreateUserUseCase(ILoggerPort logger)
    {
        _logger = logger;
    }
    
    public async Task<User> HandleAsync(User user)
    {
        _logger.Info("Iniciando creación de usuario");
        
        try
        {
            // ... lógica de negocio ...
            
            _logger.Info("Usuario creado exitosamente", new Dictionary<string, string>
            {
                { "UserId", user.Id.ToString() },
                { "Email", user.Email }
            });
            
            return user;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al crear usuario", ex, new Dictionary<string, string>
            {
                { "Email", user.Email }
            });
            throw;
        }
    }
}
```

### Logging Automático de EF Core

El `LoggingInterceptor` captura automáticamente operaciones de base de datos:

```csharp
// En cualquier caso de uso
_db.Users.Add(user);
await _db.SaveChangesAsync(); 
// ← El interceptor genera logs automáticamente:
//   - DEBUG: "Operación pendiente: CREATE en Users"
//   - INFO: "Operación exitosa: 1 entidad afectada"
```

### Ejemplos de Uso por Nivel

```csharp
// INFO - Información general
_logger.Info("Usuario autenticado exitosamente");
_logger.Info("Proceso completado", new Dictionary<string, string>
{
    { "TiempoEjecucion", "150ms" },
    { "RegistrosProcesados", "100" }
});

// ERROR - Errores y excepciones
_logger.Error("Error al procesar pago");
_logger.Error("Error al procesar pago", ex, new Dictionary<string, string>
{
    { "PaymentId", paymentId },
    { "Amount", amount.ToString() }
});

// WARNING - Advertencias
_logger.Warning("Tiempo de respuesta lento", new Dictionary<string, string>
{
    { "TiempoRespuesta", "5000ms" },
    { "Umbral", "3000ms" }
});

// DEBUG - Información de depuración
_logger.Debug("Validando datos de entrada", new Dictionary<string, string>
{
    { "Email", email },
    { "Validacion", "OK" }
});
```

## Estructura de Table Storage

### PartitionKey
Formato: `{servicioOrigen}-{yyyyMM}`
Ejemplo: `SaludSaUsuariosApi-202502`

### RowKey
GUID único del log (generado por Event Grid o Function)

### Campos Comunes
- `nivel`: "INFO", "ERROR", "WARNING", "DEBUG"
- `mensaje`: Mensaje del log
- `servicioOrigen`: Nombre del microservicio
- `correlacionId`: ID de correlación (del header X-Correlation-Id)
- `timestamp`: Fecha/hora UTC del log
- `usuario`: Usuario relacionado (opcional)
- `ipCliente`: IP del cliente (opcional)
- `excepcion`: Mensaje de excepción si es ERROR (opcional)
- `stackTrace`: Stack trace si es ERROR (opcional)
- `propiedades`: JSON con propiedades adicionales (opcional)

## Configuración en Azure

### 1. Event Grid Subscription para Logs

Crear suscripción en el Event Grid Topic `evt-auditoria-dev`:

1. Ir al Event Grid Topic: `evt-auditoria-dev`
2. **Event subscriptions** → **+ Event Subscription**
3. Configurar:
   - **Name:** `sub-auditoria-fn-logging`
   - **Event Schema:** Cloud Event Schema
   - **Endpoint Type:** Azure Function
   - **Endpoint:** Seleccionar Function App
     - Subscription: tu suscripción
     - Resource Group: `gr-nexsa-dev`
     - Function App: `fn-auditoria-dev`
     - Function: `fn-logging-procesar`
4. **Filters:**
   - **Subject Begins With:** `log.operacional`
5. **Create**

### 2. Azure Function App Settings

En `fn-auditoria-dev` → **Configuration** → **Application settings**:

Agregar/Actualizar:
```
APPLICATIONINSIGHTS_CONNECTION_STRING = <<Connection String de Application Insights>>
LogTableName = LogsOperacionales
PersistirLogsEnTableStorage = true
```

**Nota:** `PersistirLogsEnTableStorage` debe ser `true` para que los logs se guarden en Table Storage.

### 3. Crear Tabla en Azure Table Storage

**Desde Azure Portal:**
1. Ir al Storage Account usado por `fn-auditoria-dev`
2. **Data storage** → **Tables**
3. **+ Table**
4. Nombre: `LogsOperacionales`
5. **Create**

**Desde Azure CLI:**
```bash
az storage table create \
  --name LogsOperacionales \
  --account-name <<nombre-storage-account>> \
  --resource-group gr-nexsa-dev
```

## Despliegue

### 1. Desplegar Azure Function

```bash
# 1. Navegar al proyecto Function
cd src/SaludSaLoggingFunction/SaludSaLoggingFunction.Function

# 2. Compilar en Release
dotnet build -c Release

# 3. Publicar
dotnet publish -c Release

# 4. Desplegar (requiere Azure Functions Core Tools)
func azure functionapp publish fn-auditoria-dev
```

### 2. Verificar Funciones Desplegadas

En Azure Portal → Function App → **Functions**:
- Debe aparecer `fn-logging-procesar`

## Notas Importantes

1. **Asíncrono**: Los logs se publican de forma asíncrona y no bloquean el flujo principal
2. **CorrelacionId**: Se obtiene del header `X-Correlation-Id` (generado en API Management o manualmente)
3. **Comparte Event Grid Topic**: Por defecto, logging y auditoría usan el mismo Event Grid Topic (`evt-auditoria-dev`)
4. **Table Storage Obligatorio**: Los logs SIEMPRE se almacenan en Table Storage si `PersistirLogsEnTableStorage = true`
5. **Application Insights Opcional**: Se envía a Application Insights si está configurado `APPLICATIONINSIGHTS_CONNECTION_STRING`
6. **Fallback de Configuración**: Si no se configura `Logging:EventGrid`, usa `EventGrid` como fallback

## Troubleshooting

### Los logs no aparecen en Application Insights

1. Verificar `APPLICATIONINSIGHTS_CONNECTION_STRING` en Function App Settings
2. Verificar que la Function `fn-logging-procesar` esté desplegada
3. Revisar logs de la Function en Application Insights
4. Verificar que Event Grid Subscription esté configurada correctamente

### Los logs no se guardan en Table Storage

1. Verificar que la tabla `LogsOperacionales` exista
2. Verificar `PersistirLogsEnTableStorage = true` en Function App Settings
3. Verificar que `LogTableName = LogsOperacionales` esté configurado
4. Revisar logs de la Function para ver errores

### Los logs no se publican a Event Grid

1. Verificar configuración de Event Grid en `appsettings.json`
2. Verificar que `AddEventGridLogging()` esté llamado en `Program.cs`
3. Verificar que `ILoggerPort` esté registrado correctamente
4. Verificar que el Event Grid Topic esté accesible

### Los logs no tienen CorrelacionId

1. Verificar que el header `X-Correlation-Id` esté presente en las requests
2. Si usas API Management, verificar que esté configurado para generar el header
3. Si no usas API Management, agregar manualmente el header en las requests

## Comparación con Auditoría

| Aspecto | Logging | Auditoría |
|---------|---------|-----------|
| **Propósito** | Logs operacionales (INFO, ERROR, WARNING, DEBUG) | Eventos de negocio críticos (cambios en entidades, APIs externas, autenticación) |
| **Tipo de Evento** | `log.operacional` | `auditoria.cambio.critico`, `auditoria.api.externa`, `auditoria.autenticacion` |
| **Tabla Storage** | `LogsOperacionales` | `AuditoriaEventos` |
| **Function** | `fn-logging-procesar` | `fn-auditoria-registrar` |
| **Subscription** | `sub-auditoria-fn-logging` | `sub-auditoria-fn-registrar` |
| **Application Insights** | Opcional pero recomendado | Opcional |
| **Table Storage** | Obligatorio si `PersistirLogsEnTableStorage = true` | Siempre obligatorio |
| **Uso** | Debugging, monitoreo, troubleshooting | Compliance, trazabilidad, auditoría legal |

## Ejemplo Completo

```csharp
using SaludSa.LoggingApi.Abstractions;

public class CreateUserUseCase
{
    private readonly AppDbContext _db;
    private readonly ILoggerPort _logger;
    
    public CreateUserUseCase(AppDbContext db, ILoggerPort logger)
    {
        _db = db;
        _logger = logger;
    }
    
    public async Task<User> HandleAsync(User user)
    {
        _logger.Info("Iniciando creación de usuario", new Dictionary<string, string>
        {
            { "Email", user.Email }
        });
        
        try
        {
            _db.Users.Add(user);
            await _db.SaveChangesAsync();
            // ← LoggingInterceptor genera logs automáticos aquí
            
            _logger.Info("Usuario creado exitosamente", new Dictionary<string, string>
            {
                { "UserId", user.Id.ToString() },
                { "Email", user.Email }
            });
            
            return user;
        }
        catch (Exception ex)
        {
            _logger.Error("Error al crear usuario", ex, new Dictionary<string, string>
            {
                { "Email", user.Email },
                { "Error", ex.Message }
            });
            throw;
        }
    }
}
```

Este código generará:
1. Log INFO manual: "Iniciando creación de usuario"
2. Log DEBUG automático (del interceptor): "Operación pendiente: CREATE en Users"
3. Log INFO automático (del interceptor): "Operación exitosa: 1 entidad afectada"
4. Log INFO manual: "Usuario creado exitosamente"
5. Si hay error: Log ERROR manual con excepción

Todos estos logs se publican a Event Grid y se procesan por la Function, guardándose en Application Insights y Table Storage.

