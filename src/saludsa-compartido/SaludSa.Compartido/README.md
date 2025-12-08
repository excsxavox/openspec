# Compartido - Class Library de Funcionalidades Compartidas

Esta biblioteca contiene funcionalidades genéricas y reutilizables para todos los servicios del monorepo.

## Estructura

```
Compartido/
├── Dominio/                    # Abstracciones base del dominio
│   ├── Eventos/               # Eventos de dominio
│   ├── Excepciones/           # Excepciones del dominio
│   └── Resultados/            # Clases Resultado<T> para operaciones
└── Infraestructura/           # Utilidades técnicas compartidas
    ├── Conexiones/            # Factories de conexión a Microsoft Fabric
    └── InyeccionDependencias.cs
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

## Referencia

- Ver ejemplos en: `src/Servicios/Reportes/Reportes.Infraestructura/Ejemplos/`

