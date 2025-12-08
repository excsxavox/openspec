# Guía de Instalación y Configuración de SaludSaLoggingApi

## 📦 Instalación del Paquete NuGet

### Opción 1: Desde línea de comandos

```bash
# Agregar el paquete a un proyecto
dotnet add package SaludSaLoggingApi --version 1.0.0 --source C:\Users\julio.pazmino\packages
```

### Opción 2: Editar el archivo .csproj

Agregar en el archivo `.csproj` del proyecto que necesita logging/auditoría:

```xml
<ItemGroup>
  <PackageReference Include="SaludSaLoggingApi" Version="1.0.0" />
</ItemGroup>
```

**Nota:** Asegúrate de que el archivo `nuget.config` en la raíz del proyecto tenga configurado el source local:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" protocolVersion="3" />
    <add key="LocalPackages" value="C:\Users\julio.pazmino\packages" />
  </packageSources>
</configuration>
```

## ⚙️ Configuración en appsettings.json

Agregar la siguiente configuración:

```json
{
  "EventGrid": {
    "TopicEndpoint": "https://evt-auditoria-dev.{region}.eventgrid.azure.net/api/events",
    "TopicKey": "<<OBTENER-DESDE-PORTAL-AZURE>>"
  },
  "Logging": {
    "EventGrid": {
      "TopicEndpoint": "https://evt-logs-dev.{region}.eventgrid.azure.net/api/events",
      "TopicKey": "<<OBTENER-DESDE-PORTAL-AZURE>>"
    }
  },
  "Auditoria": {
    "ServicioOrigen": "NombreDeTuMicroservicio"
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=TuBaseDeDatos;Trusted_Connection=True;TrustServerCertificate=True;"
  },
  "ApplicationInsights": {
    "ConnectionString": "InstrumentationKey=<<TU-KEY>>;IngestionEndpoint=https://..."
  }
}
```

**Nota:** Si no configuras `Logging:EventGrid`, el sistema usará `EventGrid` como fallback (comparte el mismo Topic que auditoría).

## 🔧 Configuración en Program.cs

### Configuración Completa (Logging + Auditoría)

```csharp
using Microsoft.EntityFrameworkCore;
using SaludSa.LoggingApi.Abstractions;
using SaludSa.LoggingApi.EventGrid;
using TuProyecto.Infrastructure.Persistence; // Tu DbContext

var builder = WebApplication.CreateBuilder(args);

// 1. Configurar Application Insights (opcional)
builder.Services.AddApplicationInsightsTelemetry();

// 2. Obtener nombre del servicio
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] 
    ?? "TuMicroservicio";

// 3. Configurar LOGGING con Event Grid
builder.Services.AddEventGridLogging(builder.Configuration, servicioOrigen);

// 4. Configurar AUDITORÍA con Event Grid
builder.Services.AddEventGridAuditoria(builder.Configuration, servicioOrigen);

// 5. Configurar EF Core con interceptor de auditoría
builder.Services.AddDbContext<TuDbContext>((sp, options) =>
{
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"));
    
    // Agregar interceptor de auditoría automática
    var auditoria = sp.GetRequiredService<IAuditoriaPort>();
    var httpContextAccessor = sp.GetService<IHttpContextAccessor>();
    
    // Factory opcional para crear eventos personalizados
    Func<Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry, AuditoriaEventoBase>? eventoFactory = null;
    
    // Si quieres eventos personalizados, descomenta y personaliza:
    // eventoFactory = (entry) => new TuEventoPersonalizado { ... };
    
    options.AddInterceptors(
        new AuditoriaInterceptor(auditoria, httpContextAccessor, servicioOrigen, eventoFactory));
});

// 6. Registrar HttpClient (para servicios que consumen APIs externas)
builder.Services.AddHttpClient();

// ... resto de la configuración
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// ... configuración del pipeline
app.Run();
```

### Configuración Mínima (Solo Logging)

```csharp
using SaludSa.LoggingApi.EventGrid;

var builder = WebApplication.CreateBuilder(args);
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "TuMicroservicio";

// Solo logging
builder.Services.AddEventGridLogging(builder.Configuration, servicioOrigen);

// ... resto de la configuración
```

### Configuración Mínima (Solo Auditoría)

```csharp
using SaludSa.LoggingApi.EventGrid;

var builder = WebApplication.CreateBuilder(args);
var servicioOrigen = builder.Configuration["Auditoria:ServicioOrigen"] ?? "TuMicroservicio";

// Solo auditoría
builder.Services.AddEventGridAuditoria(builder.Configuration, servicioOrigen);

// ... resto de la configuración
```

## 📝 Uso en el Código

### Usar Logging

```csharp
using SaludSa.LoggingApi.Abstractions;

public class MiServicio
{
    private readonly ILoggerPort _logger;
    
    public MiServicio(ILoggerPort logger)
    {
        _logger = logger;
    }
    
    public void MiMetodo()
    {
        _logger.Info("Iniciando operación");
        
        try
        {
            // Tu lógica aquí
            _logger.Info("Operación completada", new Dictionary<string, string>
            {
                { "Resultado", "Exitoso" }
            });
        }
        catch (Exception ex)
        {
            _logger.Error("Error en operación", ex, new Dictionary<string, string>
            {
                { "Operacion", "MiMetodo" }
            });
            throw;
        }
    }
}
```

### Usar Auditoría

```csharp
using SaludSa.LoggingApi.Abstractions;
using TuProyecto.Domain.Events; // Tus eventos que heredan de AuditoriaEventoBase

public class MiServicio
{
    private readonly IAuditoriaPort _auditoria;
    
    public MiServicio(IAuditoriaPort auditoria)
    {
        _auditoria = auditoria;
    }
    
    public async Task LlamarApiExterna()
    {
        var evento = new ApiExternaEvento
        {
            NombreApiExterna = "api-externa.com",
            UrlRequest = "https://api-externa.com/endpoint",
            MetodoHttp = "POST",
            // ... otros campos
        };
        
        // El evento se publica automáticamente a Event Grid
        await _auditoria.RegistrarEventoAsync(evento);
    }
}
```

## ✅ Verificación

Después de configurar, verifica que:

1. ✅ El paquete se instaló correctamente: `dotnet restore`
2. ✅ La solución compila: `dotnet build`
3. ✅ La aplicación inicia sin errores
4. ✅ Los eventos se publican a Event Grid (verificar en Azure Portal)

## 🔍 Troubleshooting

### Error: "EventGrid TopicEndpoint no configurado"
- Verifica que `EventGrid:TopicEndpoint` esté en `appsettings.json`
- O que `Logging:EventGrid:TopicEndpoint` esté configurado

### Error: "Package not found"
- Verifica que el paquete esté empaquetado: `dotnet pack` en `SaludSaLoggingApi`
- Verifica que `nuget.config` tenga el source local configurado
- Limpia la caché: `dotnet nuget locals all --clear`

### Los eventos no llegan a Event Grid
- Verifica las credenciales en `appsettings.json`
- Verifica que el Event Grid Topic exista en Azure
- Revisa los logs de Application Insights

