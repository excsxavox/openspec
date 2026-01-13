# Compartido - Class Library de Funcionalidades Compartidas

Esta biblioteca contiene funcionalidades genéricas y reutilizables para todos los servicios del monorepo.

## Estructura

```
Compartido/
├── Aplicacion/                 # Contratos y abstracciones de aplicación
│   ├── Abstracciones/         # ICasoDeUso, IComando, IConsulta
│   ├── Contratos/             # RespuestaApi, DTOs compartidos
│   └── Extensiones/           # Extensiones para ControllerBase
├── Dominio/                    # Abstracciones base del dominio
│   ├── Eventos/               # Eventos de dominio
│   ├── Excepciones/           # Excepciones del dominio
│   └── Resultados/            # Clases Resultado<T> para operaciones
├── Grpc/                       # Clientes gRPC para comunicación entre servicios
│   ├── Clientes/              # ICatalogosGrpcClient, implementaciones
│   ├── Contratos/             # DTOs de respuesta gRPC
│   └── Protos/                # Archivos .proto
├── Infraestructura/           # Utilidades técnicas compartidas
│   ├── Conexiones/            # Factories de conexión a Microsoft Fabric
│   └── InyeccionDependencias.cs
└── Logging/                    # Sistema de logging y auditoría
    ├── Abstractions/          # ILoggerPort, IAuditoriaPort
    ├── EventGrid/             # Adaptadores para Azure Event Grid
    └── KeyVault/              # Integración con Azure Key Vault
```

## Conexión a Microsoft Fabric

### Configuración

Agregar en `appsettings.json` del servicio que use la conexión:

```json
{
  "Fabric": {
    "Server": "tu-server.datawarehouse.fabric.microsoft.com",
    "Database": "nombre_lakehouse",
    "TenantId": "tu-tenant-id",
    "ClientId": "tu-client-id",
    "ClientSecret": "tu-client-secret",
    "UseManagedIdentity": false,
    "CommandTimeout": 30
  }
}
```

### Registro en DI

En `Program.cs`:

```csharp
using Compartido.Infraestructura;

builder.Services.AgregarFabricConnection(builder.Configuration, "Fabric");
```

### Opción 1: SqlClient Directo (Para Stored Procedures)

```csharp
using Compartido.Infraestructura.Conexiones;

public class MiServicio
{
    private readonly IFabricSqlConnectionFactory _connectionFactory;

    public MiServicio(IFabricSqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task EjecutarStoredProcedureAsync()
    {
        await using var connection = await _connectionFactory.CreateConnectionAsync();
        
        using var command = new SqlCommand("SP_NombreProcedimiento", (SqlConnection)connection)
        {
            CommandType = CommandType.StoredProcedure
        };
        
        command.Parameters.AddWithValue("@Parametro1", "valor");
        
        await using var reader = await command.ExecuteReaderAsync();
        // Procesar resultados...
    }
}
```

### Opción 2: Entity Framework Core

1. Crear tu DbContext:

```csharp
public class MiDbContext : DbContext
{
    public MiDbContext(DbContextOptions<MiDbContext> options)
        : base(options)
    {
    }
    
    // Tus DbSet aquí
}
```

2. Registrar el factory en `Program.cs`:

```csharp
builder.Services.AgregarFabricDbContext<MiDbContext>(
    options => new MiDbContext(options));
```

3. Usar el factory:

```csharp
public class MiServicio
{
    private readonly IFabricDbContextFactory<MiDbContext> _dbContextFactory;

    public MiServicio(IFabricDbContextFactory<MiDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task ConsultarAsync()
    {
        await using var context = await _dbContextFactory.CreateDbContextAsync();
        
        var resultados = await context.MiEntidad
            .Where(x => x.Campo == "valor")
            .ToListAsync();
    }
}
```

## Autenticación

La conexión usa Azure AD Token automáticamente. Puedes usar:

- **Service Principal**: Configura `ClientId`, `ClientSecret` y `TenantId`
- **Managed Identity**: Configura `UseManagedIdentity: true` (para aplicaciones en Azure)

## Estructura de Respuesta Estándar

Todas las APIs del monorepo deben usar `RespuestaApi<T>` para mantener consistencia en las respuestas.

### Uso Básico

```csharp
using SaludSa.Compartido.Aplicacion.Extensiones;

[ApiController]
public class MiControlador : ControllerBase
{
    // Respuesta exitosa con datos
    [HttpGet]
    public IActionResult Obtener()
    {
        var datos = new { Id = 1, Nombre = "Ejemplo" };
        return this.Ok(datos, "Datos obtenidos exitosamente");
    }

    // Respuesta de error
    [HttpPost]
    public IActionResult Crear([FromBody] RequestDto request)
    {
        if (string.IsNullOrEmpty(request.Nombre))
        {
            return this.BadRequest("El nombre es requerido");
        }
        return this.Ok("Recurso creado exitosamente");
    }
}
```

### Estructura de Respuesta

```json
{
  "data": { /* Datos procesados por el API */ },
  "resultado": {
    "codigo": 200,
    "mensaje": "Operación exitosa",
    "detalle": []
  }
}
```

Para más detalles, ver: [README_RespuestaApi.md](Aplicacion/README_RespuestaApi.md)

## Cliente gRPC de Catálogos

El módulo incluye un cliente gRPC para consumir el servicio de Catálogos desde otros microservicios.

### Configuración

Agregar en `appsettings.json`:

```json
{
  "gRPC": {
    "CatalogosUrl": "http://localhost:5006"
  }
}
```

### Registro en DI

En `Program.cs`:

```csharp
using SaludSa.Compartido.Infraestructura;

builder.Services.AgregarClienteGrpcCatalogos(builder.Configuration);
```

### Uso en Servicios

```csharp
using SaludSa.Compartido.Grpc.Clientes;

public class MiServicio
{
    private readonly ICatalogosGrpcClient _catalogos;

    public MiServicio(ICatalogosGrpcClient catalogos)
    {
        _catalogos = catalogos;
    }

    public async Task<string> ObtenerProvincias()
    {
        var respuesta = await _catalogos.ObtenerCatalogoAsync("provincias");
        return respuesta.DatosJson;
    }
}
```

### Métodos Disponibles

| Método | Descripción |
|--------|-------------|
| `PrecargarCatalogosAsync()` | Ejecuta precarga de catálogos |
| `ObtenerCatalogoAsync(tipo, id?)` | Obtiene catálogo como JSON |
| `ObtenerProvinciasAsync<T>()` | Obtiene provincias tipadas |
| `ObtenerCiudadesAsync<T>(provinciaId)` | Obtiene ciudades por provincia |
| `ObtenerPlanesAsync<T>(sponsorId)` | Obtiene planes por sponsor |

Para más detalles, ver: [guia-uso-grpc-catalogos.md](../../docs/guia-uso-grpc-catalogos.md)

---

## Cliente gRPC de Seguridad

Cliente para consumir el servicio de Seguridad (encriptación/desencriptación de datos sensibles).

### Configuración

Agregar en `appsettings.json`:

```json
{
  "gRPC": {
    "SeguridadUrl": "http://localhost:5009"
  }
}
```

### Registro en DI

En `Program.cs`:

```csharp
using SaludSa.Compartido.Infraestructura;

builder.Services.AgregarClienteGrpcSeguridad(builder.Configuration);
```

### Uso en Servicios

```csharp
using SaludSa.Compartido.Grpc.Clientes;

public class MiServicio
{
    private readonly ISeguridadGrpcClient _seguridad;

    public MiServicio(ISeguridadGrpcClient seguridad)
    {
        _seguridad = seguridad;
    }

    public async Task<string> GuardarTarjetaCredito(string numeroTarjeta)
    {
        // Encriptar antes de guardar
        var datoEncriptado = await _seguridad.EncriptarAsync(
            numeroTarjeta, 
            "SaludSa.DatosFinancieros");
        
        // Guardar datoEncriptado en base de datos
        return datoEncriptado;
    }

    public async Task<string> ObtenerTarjetaCredito(string datoEncriptado)
    {
        // Desencriptar al recuperar
        var numeroTarjeta = await _seguridad.DesencriptarAsync(
            datoEncriptado, 
            "SaludSa.DatosFinancieros");
        
        return numeroTarjeta;
    }
}
```

### Métodos Disponibles

| Método | Descripción |
|--------|-------------|
| `EncriptarAsync(datoPlano, proposito)` | Encripta un dato sensible usando un propósito específico |
| `DesencriptarAsync(datoEncriptado, proposito)` | Desencripta un dato usando el mismo propósito usado para encriptar |

### Propósitos Disponibles

- `SaludSa.DatosUsuario` - Datos de usuarios
- `SaludSa.DatosVenta` - Información de ventas
- `SaludSa.DatosMedicos` - Información médica
- `SaludSa.DatosFinancieros` - Información financiera (tarjetas, cuentas)
- `SaludSa.DatosIdentificacion` - Identificación personal
- `SaludSa.DatosContacto` - Información de contacto
- `SaludSa.Tokens` - Tokens y credenciales temporales
- `SaludSa.Autenticacion` - Información de autenticación

**Importante:** El propósito debe ser el mismo al encriptar y desencriptar.

---

## Mejoras Implementadas

### Conexiones a Fabric

- ✅ Logging mejorado en todas las operaciones de conexión
- ✅ Manejo de errores mejorado con mensajes descriptivos
- ✅ Soporte para Entity Framework Core y SqlClient directo
- ✅ Configuración a nivel de API (dominio) mediante `appsettings.json`

### Estructura de Respuesta

- ✅ `RespuestaApi<T>` para respuestas estándar
- ✅ Extensiones para `ControllerBase` para facilitar su uso
- ✅ Soporte para respuestas exitosas y de error
- ✅ Manejo automático de excepciones

## Referencia

- Ver ejemplos en: `src/saludsa-reportes-api/SaludSa.Reportes.Infraestructura/Ejemplos/`
- Documentación de RespuestaApi: `Aplicacion/README_RespuestaApi.md`

