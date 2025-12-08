# Guía de Implementación de Auditoría

Este documento explica cómo funciona el sistema de auditoría implementado según el requerimiento técnico H1LP1.

## Arquitectura

```
Microservicio → Event Grid Topic → Azure Function → Table Storage
```

### Flujo de Auditoría

1. **Microservicio** publica evento a Event Grid (asíncrono, no bloquea)
2. **Event Grid** valida y enruta a la suscripción
3. **Azure Function** recibe, valida, normaliza e inserta en Table Storage
4. **Table Storage** almacena todos los eventos de auditoría

## Componentes Implementados

### 1. NuGet Package: `SaludSaLoggingApi`

**Todos los componentes de auditoría están en el paquete NuGet `SaludSaLoggingApi` para ser reutilizables por todos los microservicios.**

#### 1.1. Abstracciones (`SaludSaLoggingApi.Abstractions`)

- `AuditoriaEventoBase`: Clase base abstracta con campos comunes (CorrelacionId, ServicioOrigen, Usuario, IpCliente, FechaEvento, TipoEvento)
- `IAuditoriaPort`: Interfaz que define el método genérico `RegistrarEventoAsync<T>(T evento)` donde T debe heredar de `AuditoriaEventoBase`

#### 1.2. Implementación Event Grid (`SaludSaLoggingApi.EventGrid`)

- `EventGridAuditoriaAdapter`: Implementa `IAuditoriaPort`
  - Publica eventos a Event Grid usando `EventGridPublisherClient`
  - Completa automáticamente campos comunes (correlacionId, usuario, IP) desde HttpContext
  - Ejecución asíncrona (fire-and-forget) que no bloquea la aplicación

- `AuditoriaInterceptor`: Interceptor de EF Core que hereda de `SaveChangesInterceptor`
  - Captura automáticamente cambios en entidades cuando se llama a `SaveChangesAsync()`
  - Detecta cambios: Added, Modified, Deleted
  - Genera eventos tipo `auditoria.cambio.critico`
  - Permite factory personalizada para crear eventos específicos del microservicio

- `ServiceCollectionExtensions`: Métodos de extensión para configuración
  - `AddEventGridAuditoria(IConfiguration, string servicioOrigen)`: Configura todo el sistema de auditoría

### 2. Eventos del Microservicio (`SaludSaUsuariosApi.Domain/Events`)

Los eventos específicos del microservicio heredan de `AuditoriaEventoBase` del NuGet:

- `ApiExternaEvento`: Para auditoría de consumo de APIs externas
- `CambioCriticoEvento`: Para auditoría de cambios en entidades
- `AutenticacionEvento`: Para auditoría de eventos de autenticación

### 5. Azure Function (`MyApp.Function`)

- `FnAuditoriaRegistrar`: Procesa eventos de Event Grid
- Valida estructura JSON
- Inserta en Table Storage con PartitionKey y RowKey correctos
- Maneja duplicados (409 Conflict)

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
  "EventGrid": {
    "TopicEndpoint": "https://evt-auditoria-dev.region.eventgrid.azure.net/api/events",
    "TopicKey": "<<TU-EVENT-GRID-KEY>>"
  },
  "Auditoria": {
    "ServicioOrigen": "SaludSaUsuariosApi"
  }
}
```

### 3. Configuración en Program.cs

```csharp
using SaludSa.LoggingApi.EventGrid;

var builder = WebApplication.CreateBuilder(args);
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "SaludSaUsuariosApi";

// Configurar auditoría con Event Grid (método de extensión del NuGet)
builder.Services.AddEventGridAuditoria(builder.Configuration, servicioOrigen);

// Configurar EF Core con interceptor de auditoría
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseSqlServer(connectionString);
    
    var auditoria = sp.GetRequiredService<IAuditoriaPort>();
    var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
    
    // Factory opcional para crear eventos personalizados
    Func<EntityEntry, AuditoriaEventoBase> eventoFactory = (entry) =>
    {
        return new CambioCriticoEvento
        {
            Entidad = entry.Entity.GetType().Name,
            IdEntidad = entry.Entity.GetType().GetProperty("Id")?.GetValue(entry.Entity)?.ToString() ?? Guid.NewGuid().ToString(),
            Accion = entry.State switch
            {
                EntityState.Added => "CREATE",
                EntityState.Modified => "UPDATE",
                EntityState.Deleted => "DELETE",
                _ => "UNKNOWN"
            },
            // ... otros campos
        };
    };
    
    options.AddInterceptors(new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen, eventoFactory));
});
```

### 2. Variables de Entorno de Azure Function

```json
{
  "AzureWebJobsStorage": "DefaultEndpointsProtocol=https;AccountName=...",
  "TableName": "AuditoriaEventos",
  "APPLICATIONINSIGHTS_CONNECTION_STRING": "..."
}
```

## Uso

### Auditoría Automática de Cambios en Entidades

El interceptor captura automáticamente los cambios cuando se llama a `SaveChangesAsync()`:

```csharp
// En cualquier caso de uso
_db.Users.Add(user);
await _db.SaveChangesAsync(); // ← El interceptor captura el cambio automáticamente
```

### Auditoría Manual de APIs Externas

```csharp
using SaludSa.LoggingApi.Abstractions;
using SaludSa.UsuariosApi.Domain.Events;

public class MiServicio
{
    private readonly IAuditoriaPort _auditoria;

    public async Task<string> LlamarApiExternaAsync(string url)
    {
        var evento = new ApiExternaEvento
        {
            CorrelacionId = Guid.NewGuid().ToString(),
            NombreApiExterna = "MiApiExterna",
            UrlRequest = url,
            MetodoHttp = "GET",
            FechaHoraRequest = DateTime.UtcNow,
            ServicioOrigen = "SaludSaUsuariosApi",
            TipoEvento = "auditoria.api.externa",
            FechaEvento = DateTime.UtcNow
            // ... otros campos específicos
        };

        // Publicar de forma asíncrona (método genérico del NuGet)
        await _auditoria.RegistrarEventoAsync(evento);
    }
}
```

### Auditoría de Autenticación

```csharp
using SaludSa.LoggingApi.Abstractions;
using SaludSa.UsuariosApi.Domain.Events;

var evento = new AutenticacionEvento
{
    CorrelacionId = correlacionId,
    ProveedorIdentidad = "EntraID",
    ResultadoAutenticacion = "SUCCESS", // o "FAILED"
    Usuario = "usuario@dominio.com",
    IpCliente = "192.168.1.1",
    Dispositivo = "Chrome/Windows",
    ServicioOrigen = "SaludSaUsuariosApi",
    TipoEvento = "auditoria.autenticacion",
    FechaEvento = DateTime.UtcNow
};

// Método genérico del NuGet
await _auditoria.RegistrarEventoAsync(evento);
```

## Estructura de Table Storage

### PartitionKey
Formato: `{servicioOrigen}-{yyyyMM}`
Ejemplo: `MyApp-202511`

### RowKey
GUID único del evento (generado por Event Grid o Function)

### Campos Comunes
- `tipoEvento`: "auditoria.api.externa", "auditoria.cambio.critico", "auditoria.autenticacion"
- `servicioOrigen`: Nombre del microservicio
- `correlacionId`: ID de correlación (del header X-Correlation-Id)
- `fechaEvento`: Fecha/hora UTC del evento
- `usuario`: Usuario relacionado (opcional)
- `ipCliente`: IP del cliente (opcional)

### Campos Específicos por Tipo

#### auditoria.api.externa
- `nombreApiExterna`
- `urlRequest`
- `metodoHttp`
- `payloadRequest`
- `payloadResponse`
- `resultadoHttp`
- `fechaHoraRequest`
- `fechaHoraResponse`
- `tiempoRespuestaMs`
- `exito`

#### auditoria.cambio.critico
- `entidad`
- `idEntidad`
- `accion` (CREATE, UPDATE, DELETE)
- `valoresAntes`
- `valoresDespues`

#### auditoria.autenticacion
- `proveedorIdentidad`
- `resultadoAutenticacion` (SUCCESS, FAILED)
- `motivoFallo`
- `dispositivo`

## Despliegue

### 1. Crear Event Grid Topic

```bash
az eventgrid topic create \
  --name evt-auditoria-dev \
  --location eastus \
  --resource-group mi-rg
```

### 2. Crear Azure Function

```bash
az functionapp create \
  --name fn-auditoria-registrar-dev \
  --storage-account stlogauditdev \
  --consumption-plan-location eastus \
  --resource-group mi-rg \
  --runtime dotnet-isolated
```

### 3. Crear Table Storage

```bash
az storage table create \
  --name AuditoriaEventos \
  --account-name stlogauditdev
```

### 4. Configurar Event Grid Subscription

```bash
az eventgrid event-subscription create \
  --name fn-auditoria-registrar \
  --source-resource-id /subscriptions/.../evt-auditoria-dev \
  --endpoint-type azurefunction \
  --endpoint /subscriptions/.../fn-auditoria-registrar-dev/functions/fn-auditoria-registrar
```

## Notas Importantes

1. **Asíncrono**: Los eventos se publican de forma asíncrona y no bloquean el flujo principal
2. **CorrelacionId**: Se obtiene del header `X-Correlation-Id` (generado en API Management)
3. **Duplicados**: La Function maneja duplicados (409 Conflict) - si el RowKey ya existe, se ignora
4. **Reintentos**: Event Grid maneja reintentos automáticamente (hasta 20 intentos)
5. **DLQ**: Después de 20 reintentos fallidos, Event Grid envía a Dead Letter Queue (Blob Storage)

## Troubleshooting

### Los eventos no llegan a Table Storage

1. Verificar configuración de Event Grid en `appsettings.json`
2. Verificar que la Function esté desplegada y activa
3. Revisar logs de Application Insights de la Function
4. Verificar que la suscripción de Event Grid esté configurada correctamente

### Errores de compilación

1. Verificar que todos los paquetes NuGet estén instalados
2. Ejecutar `dotnet restore`
3. Verificar que las versiones de .NET sean compatibles (net8.0)

