---
name: grpc-contracts
description: Guía para trabajar con contratos gRPC, incluyendo definición de servicios .proto, interfaces de clientes, e implementaciones. Validar siempre que el contrato exista antes de crear cliente. Aplica a cambios en servicios inter-microservicios.
---

# Contratos gRPC - Estándar SaludSA

## Instrucciones Generales

**OBLIGATORIO**: Para comunicación entre microservicios, usar gRPC. NUNCA usar HTTP REST. Seguir esta guía para mantener consistencia y evitar desincronización entre servicios.

## Reglas Estrictas

### 1. Estructura de Contratos gRPC

**Ubicación obligatoria:**
```
SaludSa.Compartido/
└── Grpc/
    ├── Protos/                          # Archivos .proto
    │   ├── autenticacion.proto
    │   ├── usuarios.proto
    │   ├── catalogos.proto
    │   └── ... (uno por dominio)
    │
    ├── Clientes/                        # Interfaces de clientes gRPC
    │   ├── IAutenticacionGrpcCliente.cs
    │   ├── IUsuariosGrpcCliente.cs
    │   └── ...
    │
    └── Contratos/                       # DTOs de respuesta/solicitud
        ├── AutenticacionContratos.cs
        ├── UsuariosContratos.cs
        └── ...
```

**IMPORTANTE**: Los archivos `.proto` generan código automático en C#. No modificar directamente el código generado.

### 2. Definición de Servicios .proto

**Formato obligatorio de un servicio gRPC:**

```protobuf
// SaludSa.Compartido/Grpc/Protos/usuarios.proto
syntax = "proto3";

package saludsa.usuarios.grpc;

option csharp_namespace = "SaludSa.Compartido.Grpc.Usuarios";

// Definir mensajes de solicitud/respuesta
message ObtenerUsuarioRequest {
    string usuario_id = 1;
}

message ObtenerUsuarioResponse {
    string usuario_id = 1;
    string nombre = 2;
    string correo = 3;
    int64 fecha_creacion = 4;  // Unix timestamp
}

message CrearUsuarioRequest {
    string nombre = 1;
    string correo = 2;
}

message CrearUsuarioResponse {
    string usuario_id = 1;
    bool exitoso = 2;
    string mensaje = 3;
}

// Definir el servicio
service UsuariosGrpc {
    rpc ObtenerUsuario(ObtenerUsuarioRequest) returns (ObtenerUsuarioResponse);
    rpc CrearUsuario(CrearUsuarioRequest) returns (CrearUsuarioResponse);
    rpc ListarUsuarios(ListarUsuariosRequest) returns (ListarUsuariosResponse);
}

message ListarUsuariosRequest {
    int32 pagina = 1;
    int32 cantidad_por_pagina = 2;
}

message ListarUsuariosResponse {
    repeated ObtenerUsuarioResponse usuarios = 1;
    int32 total = 2;
}
```

**Reglas proto:**
- ✅ Usar `syntax = "proto3"` siempre
- ✅ Definir namespace CSharp explícitamente
- ✅ Numbering de campos: 1-15 (campos frecuentes), 16+ (campos infrequentes)
- ✅ Usar `repeated` para listas
- ✅ Timestamps como `int64` (Unix epoch)
- ❌ NO usar tipos que no mapeen a C# (como `bytes` para complejos - usar `string` con JSON)

### 3. Interfaz de Cliente gRPC (Puerto)

**Ubicación**: `SaludSa.Compartido/Grpc/Clientes/I{Dominio}GrpcCliente.cs`

**Formato obligatorio:**

```csharp
// SaludSa.Compartido/Grpc/Clientes/IUsuariosGrpcCliente.cs
using SaludSa.Compartido.Grpc.Usuarios;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Puerto para comunicación gRPC con el servicio de usuarios
/// </summary>
public interface IUsuariosGrpcCliente
{
    /// <summary>
    /// Obtiene un usuario por su ID
    /// </summary>
    Task<ObtenerUsuarioResponse> ObtenerUsuarioAsync(
        string usuarioId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    Task<CrearUsuarioResponse> CrearUsuarioAsync(
        CrearUsuarioRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Lista usuarios con paginación
    /// </summary>
    Task<ListarUsuariosResponse> ListarUsuariosAsync(
        ListarUsuariosRequest request,
        CancellationToken cancellationToken = default);
}
```

**Reglas:**
- ✅ Usar CancellationToken en todas las operaciones async
- ✅ XML docs para cada método
- ✅ Métodos simples y específicos
- ✅ Usar tipos generados del .proto como parámetros
- ❌ NO incluir lógica de transformación aquí

### 4. Implementación del Cliente gRPC

**Ubicación**: `{Microservicio}/Infraestructura/Clientes/{Dominio}GrpcCliente.cs`

**Formato obligatorio:**

```csharp
// Ejemplo: SaludSa.Usuarios/Infraestructura/Clientes/CatalogosGrpcCliente.cs
using Grpc.Core;
using SaludSa.Compartido.Grpc.Catalogs;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;

namespace SaludSa.Usuarios.Infraestructura.Clientes;

/// <summary>
/// Cliente gRPC para comunicarse con el servicio de catálogos
/// </summary>
public class CatalogosGrpcCliente : ICatalogosGrpcCliente
{
    private readonly CatalogosGrpc.CatalogosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogosGrpcCliente(
        CatalogosGrpc.CatalogosGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<ObtenerCatalogoResponse> ObtenerCatalogoAsync(
        string catalogoId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var request = new ObtenerCatalogoRequest { CatalogoId = catalogoId };
            
            var respuesta = await _cliente.ObtenerCatalogoAsync(
                request,
                cancellationToken: cancellationToken);
            
            return respuesta;
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Error("Catálogo no encontrado en servicio de catálogos", ex);
            throw new EntidadNoEncontradaException($"Catálogo {catalogoId} no encontrado", ex);
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
        {
            _loggerEventGrid.Error("Servicio de catálogos no disponible", ex);
            throw new ErrorOperacionException("El servicio de catálogos no está disponible", ex);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error en comunicación gRPC con servicio de catálogos", ex);
            throw new ErrorOperacionException("Error al comunicarse con el servicio de catálogos", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener catálogo", ex);
            throw new ErrorOperacionException("Error inesperado al obtener catálogo", ex);
        }
    }

    public async Task<CrearCatalogoResponse> CrearCatalogoAsync(
        CrearCatalogoRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _cliente.CrearCatalogoAsync(
                request,
                cancellationToken: cancellationToken);
            
            return respuesta;
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error al crear catálogo en servicio de catálogos", ex);
            throw new ErrorOperacionException("Error al crear catálogo", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al crear catálogo", ex);
            throw new ErrorOperacionException("Error inesperado al crear catálogo", ex);
        }
    }
}
```

**Reglas:**
- ✅ Heredar de interfaz (puerto) definida en Compartido
- ✅ Inyectar cliente gRPC generado + `ILoggerPort`
- ✅ Capturar `RpcException` y mapear a excepciones de dominio
- ✅ Loguear excepciones
- ✅ Lanzar excepciones de dominio específicas según el error
- ✅ Pasar `CancellationToken` a llamadas gRPC
- ❌ NO swallow excepciones sin loguear

### 5. Manejo de Excepciones gRPC

**Mapeo de StatusCode a excepciones de dominio:**

```csharp
catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
{
    throw new EntidadNoEncontradaException("...", ex);  // 404
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.InvalidArgument)
{
    throw new ValidacionDominioException("...", ex);    // 400
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.AlreadyExists)
{
    throw new EntidadYaExisteException("...", ex);      // 409
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.PermissionDenied)
{
    throw new ErrorOperacionException("...", ex);       // 403
}
catch (RpcException ex) when (ex.StatusCode == StatusCode.Unavailable)
{
    throw new ErrorOperacionException("...", ex);       // 503
}
catch (RpcException ex)
{
    throw new ErrorOperacionException("Error en gRPC", ex);  // Resto
}
```

### 6. Registro en Inyección de Dependencias

**Ubicación**: `{Microservicio}/Infraestructura/InyeccionDependencias.cs`

**Formato obligatorio:**

```csharp
using Grpc.Net.Client;
using SaludSa.Compartido.Grpc.Catalogs;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Usuarios.Infraestructura.Clientes;

public static IServiceCollection AgregarInfraestructura(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // ... otras configuraciones ...

    // Registrar canales gRPC
    services.AddGrpcClient<CatalogosGrpc.CatalogosGrpcClient>(o =>
    {
        o.Address = new Uri(configuration["GrpcClients:Catalogs:Url"]!);
    })
    .ConfigureChannel(o =>
    {
        o.HttpHandler = new SocketsHttpHandler
        {
            KeepAliveInterval = TimeSpan.FromSeconds(60)
        };
    });

    // Registrar cliente
    services.AddScoped<ICatalogosGrpcCliente, CatalogosGrpcCliente>();

    return services;
}
```

**Configuración en `appsettings.json`:**

```json
{
  "GrpcClients": {
    "Catalogs": {
      "Url": "https://localhost:5006"
    },
    "Usuarios": {
      "Url": "https://localhost:5003"
    }
  }
}
```

### 7. Usar Cliente en Casos de Uso

**Patrón correcto:**

```csharp
// Core/Aplicacion/CasosDeUso/CrearVentaCasoDeUso.cs
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

public class CrearVentaCasoDeUso : ICrearVentaCasoDeUso
{
    private readonly IRepositorioVenta _repositorio;
    private readonly ICatalogosGrpcCliente _catalogosCliente;  // ✅ Inyectar interfaz
    private readonly ILoggerPort _loggerEventGrid;

    public CrearVentaCasoDeUso(
        IRepositorioVenta repositorio,
        ICatalogosGrpcCliente catalogosCliente,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _catalogosCliente = catalogosCliente ?? throw new ArgumentNullException(nameof(catalogosCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<CrearVentaRespuesta> EjecutarAsync(
        CrearVentaRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Llamar servicio externo vía gRPC
            var catalogo = await _catalogosCliente.ObtenerCatalogoAsync(
                solicitud.IdCatalogo,
                cancellationToken);

            var venta = new Venta(solicitud.IdCatalogo, catalogo.Nombre);
            var ventaCreada = await _repositorio.CrearAsync(venta, cancellationToken);

            return new CrearVentaRespuesta { IdVenta = ventaCreada.IdVenta };
        }
        catch (EntidadNoEncontradaException)
        {
            throw;  // ✅ Re-lanzar excepciones de dominio
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al crear venta", ex);
            throw new ErrorOperacionException("Error al crear venta", ex);
        }
    }
}
```

## Checklist Pre-Implementación

Antes de implementar un cliente gRPC, verificar:

- [ ] ¿Existe el archivo `.proto` en `SaludSa.Compartido/Grpc/Protos/`?
- [ ] ¿Está correctamente definido el servicio y mensajes en el `.proto`?
- [ ] ¿Se ejecutó la generación de código desde el `.proto`?
- [ ] ¿Existe la interfaz cliente en `SaludSa.Compartido/Grpc/Clientes/`?
- [ ] ¿Se puede compilar `SaludSa.Compartido` sin errores?
- [ ] ¿Se van a usar excepciones de dominio para mapeos de gRPC errors?
- [ ] ¿Se va a registrar el cliente en DI con URL correcta?

## Troubleshooting

### Error: "El cliente gRPC no se genera"

**Solución:**
1. Verificar que `.proto` está en carpeta `Protos/`
2. Verificar que el proyecto tiene `<Protobuf Include="...">` en `.csproj`
3. Limpiar y rebuildar el proyecto
4. Verificar namespace en `option csharp_namespace`

### Error: "Servicio gRPC no responde"

**Causas:**
- URL incorrecta en `appsettings.json`
- Servicio remoto no está corriendo
- Firewall bloqueando puerto gRPC

**Debug:**
```csharp
try
{
    var respuesta = await _cliente.ObtenerAsync(...);
}
catch (RpcException ex)
{
    Console.WriteLine($"StatusCode: {ex.StatusCode}");
    Console.WriteLine($"Message: {ex.Message}");
    Console.WriteLine($"Detail: {ex.Status.Detail}");
}
```

### Error: "Versión incompatible de protobuf"

**Solución:** Asegurar que todos los proyectos usan la misma versión de Grpc.Net.Client

## Notas Importantes

- **Versionado de servicios**: Si cambias `.proto` de manera incompatible, incrementar versión de servicio o crear uno nuevo
- **Timeouts**: Configurar timeouts apropiados en clientes para evitar bloqueos indefinidos
- **Circuit Breaker**: Considerar Polly para resilencia (reintentos, fallback)
- **Monitoring**: Loguear todas las llamadas gRPC que fallan
- **Performance**: gRPC es mucho más rápido que HTTP REST (binario vs JSON)

---

**Proto3 Version**: 3.0
**Grpc.Net.Client**: 2.60+
**Última actualización**: 2026-04-08
