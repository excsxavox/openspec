---
name: arquitectura-hexagonal
description: Aplica automáticamente la arquitectura hexagonal al generar código. Asegura que cada caso de uso tenga su puerto de entrada y cada repositorio tenga su puerto de salida. Separa claramente Core (dominio/aplicación), Infraestructura (adaptadores) y Api (controladores). Se aplica siempre que se genere código nuevo o se modifiquen casos de uso y repositorios.
---

# Arquitectura Hexagonal

## Instrucciones Generales

**OBLIGATORIO**: Al generar código, SIEMPRE respetar la arquitectura hexagonal (Ports & Adapters). Cada caso de uso DEBE tener su puerto de entrada y cada repositorio DEBE tener su puerto de salida.

## Estructura de Capas

### Separación de Responsabilidades

```
{Microservicio}/
├── Api/                          # Capa de presentación (HTTP REST)
│   ├── PuntosFinales/           # Controladores
│   └── Program.cs                # Configuración y entrypoint
│
├── Core/                         # Capa de dominio y aplicación
│   ├── Dominio/                  # Entidades, servicios de dominio
│   ├── Aplicacion/
│   │   ├── CasosDeUso/          # Implementaciones de casos de uso
│   │   ├── Contratos/           # DTOs, Requests, Responses
│   │   └── Puertos/             # Puertos de ENTRADA Y SALIDA (interfaces de casos de uso e interfaces de repositorios)
│
└── Infraestructura/              # Capa de infraestructura (adaptadores)
    ├── Repositorios/            # Implementaciones de repositorios
    ├── Clientes/                # Clientes HTTP/gRPC
    └── InyeccionDependencias.cs # Registro de dependencias
```

## Regla 1: Casos de Uso con Puerto de Entrada

### Estructura Obligatoria

**Cada caso de uso DEBE tener:**
1. ✅ **Puerto de entrada** (interfaz) en `Core/Aplicacion/Puertos/`
2. ✅ **Implementación** en `Core/Aplicacion/CasosDeUso/`
3. ✅ **Contratos** (DTOs) en `Core/Aplicacion/Contratos/`

### Formato del Puerto de Entrada

```csharp
// Core/Aplicacion/Puertos/ICrearUsuarioCasoDeUso.cs
using SaludSa.Compartido.Aplicacion.Abstracciones;
using {Microservicio}.Core.{Dominio}.Aplicacion.Contratos;

namespace {Microservicio}.Core.{Dominio}.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un usuario
/// </summary>
public interface ICrearUsuarioCasoDeUso : ICasoDeUso<CrearUsuarioRequest, CrearUsuarioRespuesta>
{
}
```

### Formato de la Implementación

```csharp
// Core/Aplicacion/CasosDeUso/CrearUsuarioCasoDeUso.cs
using {Microservicio}.Core.{Dominio}.Aplicacion.Contratos;
using {Microservicio}.Core.{Dominio}.Dominio.Entidades;
using {Microservicio}.Core.Puertos; // o Core.Puertos.Salida
using SaludSa.Compartido.Logging.Abstractions;

namespace {Microservicio}.Core.{Dominio}.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario
/// </summary>
public class CrearUsuarioCasoDeUso : ICrearUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Ejecuta la creación de un usuario
    /// </summary>
    public async Task<CrearUsuarioRespuesta> EjecutarAsync(
        CrearUsuarioRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        // Implementación...
    }
}
```

### Tipos de Puertos de Entrada

**Caso de uso con retorno:**
```csharp
public interface ICasoDeUsoConRetorno : ICasoDeUso<TSolicitud, TRespuesta>
{
}
```

**Caso de uso sin retorno:**
```csharp
public interface ICasoDeUsoSinRetorno : ICasoDeUso<TSolicitud>
{
}
```

## Regla 2: Repositorios con Puerto de Salida

### Estructura Obligatoria

**Cada repositorio DEBE tener:**
1. ✅ **Puerto de salida** (interfaz) en `Core/Puertos/` o `Core/Puertos/Salida/`
2. ✅ **Implementación** en `Infraestructura/Repositorios/`
3. ✅ **Registro** en `Infraestructura/InyeccionDependencias.cs`

### Formato del Puerto de Salida

```csharp
// Core/Puertos/IRepositorioUsuario.cs
// o Core/Puertos/Salida/IRepositorioUsuario.cs
using {Microservicio}.Core.{Dominio}.Dominio.Entidades;

namespace {Microservicio}.Core.Puertos; // o Core.Puertos.Salida

/// <summary>
/// Puerto de salida para acceso a datos de usuarios
/// </summary>
public interface IRepositorioUsuario
{
    /// <summary>
    /// Crea un nuevo usuario
    /// </summary>
    Task<Usuario> CrearAsync(Usuario usuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un usuario por su identificador
    /// </summary>
    Task<Usuario?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default);

    /// <summary>
    /// Actualiza un usuario existente
    /// </summary>
    Task<Usuario> ActualizarAsync(Usuario usuario, CancellationToken cancellationToken = default);
}
```

### Formato de la Implementación

```csharp
// Infraestructura/Repositorios/RepositorioUsuario.cs
using Microsoft.EntityFrameworkCore;
using {Microservicio}.Core.Puertos; // o Core.Puertos.Salida
using {Microservicio}.Core.{Dominio}.Dominio.Entidades;
using {Microservicio}.Infraestructura.Data;
using SaludSa.Compartido.Logging.Abstractions;

namespace {Microservicio}.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de usuarios usando Entity Framework Core
/// </summary>
public class RepositorioUsuario : IRepositorioUsuario
{
    private readonly {Microservicio}ContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public RepositorioUsuario(
        {Microservicio}ContextoDb contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Usuario> CrearAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync(cancellationToken);
        return usuario;
    }

    // Implementación de otros métodos...
}
```

### Registro en Inyección de Dependencias

```csharp
// Infraestructura/InyeccionDependencias.cs
public static IServiceCollection AgregarInfraestructura(
    this IServiceCollection services,
    IConfiguration configuration)
{
    // ... configuración de DbContext ...

    // Registrar repositorios
    services.AddScoped<IRepositorioUsuario, RepositorioUsuario>();
    services.AddScoped<IRepositorioCompania, RepositorioCompania>();

    // Registrar casos de uso
    services.AddScoped<ICrearUsuarioCasoDeUso, CrearUsuarioCasoDeUso>();
    services.AddScoped<IObtenerUsuarioCasoDeUso, ObtenerUsuarioCasoDeUso>();

    return services;
}
```

## Regla 3: Separación de Capas

### Dependencias Permitidas

```
Api → Core (puede usar casos de uso y contratos)
Core → Compartido (puede usar abstracciones compartidas)
Infraestructura → Core (puede usar puertos y entidades)
Infraestructura → Compartido (puede usar utilidades compartidas)
```

### Dependencias PROHIBIDAS

```
❌ Core → Infraestructura (Core NO debe conocer implementaciones)
❌ Core → Api (Core NO debe conocer controladores)
❌ Dominio → Aplicacion (Dominio NO debe conocer casos de uso)
```

### Ejemplo Correcto de Flujo

```csharp
// 1. Controlador (Api) llama al caso de uso (Core)
[HttpPost]
public async Task<IActionResult> Crear([FromBody] CrearUsuarioSolicitud dto)
{
    var resultado = await _crearUsuarioCasoDeUso.EjecutarAsync(dto, cancellationToken);
    return Ok(resultado);
}

// 2. Caso de uso (Core) usa el puerto de repositorio (Core)
public class CrearUsuarioCasoDeUso : ICrearUsuarioCasoDeUso
{
    private readonly IRepositorioUsuario _repositorio; // Puerto, no implementación
    
    public async Task<CrearUsuarioRespuesta> EjecutarAsync(...)
    {
        var usuario = new Usuario(...);
        await _repositorio.CrearAsync(usuario); // Usa el puerto
    }
}

// 3. Repositorio (Infraestructura) implementa el puerto (Core)
public class RepositorioUsuario : IRepositorioUsuario
{
    // Implementación concreto con EF Core, etc.
}
```

## Regla 4: Comunicación entre Microservicios

### gRPC Obligatorio

**SIEMPRE usar gRPC para comunicación entre microservicios.** NO usar HTTP REST para comunicación inter-servicios.

### Estructura de Contratos gRPC

```
SaludSa.Compartido/
└── Grpc/
    ├── Protos/                  # Archivos .proto
    ├── Clientes/               # Interfaces de clientes gRPC
    └── Contratos/              # DTOs de respuesta gRPC
```

### Ejemplo de Cliente gRPC

```csharp
// Core/Puertos/ICatalogosGrpcCliente.cs (puerto)
public interface ICatalogosGrpcCliente
{
    Task<ObtenerCatalogoRespuesta> ObtenerCatalogoAsync(ObtenerCatalogoRequest request);
}

// Infraestructura/Clientes/CatalogosGrpcCliente.cs (implementación)
public class CatalogosGrpcCliente : ICatalogosGrpcCliente
{
    private readonly Catalogos.CatalogosClient _client;
    
    public async Task<ObtenerCatalogoRespuesta> ObtenerCatalogoAsync(...)
    {
        // Llamada gRPC
    }
}
```

## Regla 5: Independencia del Dominio

### El Dominio NO Depende de Frameworks

- ❌ NO usar `Microsoft.EntityFrameworkCore` en el dominio
- ❌ NO usar `System.Net.Http` en el dominio
- ❌ NO usar atributos de `[ApiController]` en el dominio
- ✅ Solo usar tipos primitivos, entidades y lógica de negocio pura

### Ejemplo Correcto

```csharp
// ✅ CORRECTO: Entidad de dominio sin dependencias externas
namespace {Microservicio}.Core.{Dominio}.Dominio.Entidades;

public class Usuario
{
    public Guid IdUsuario { get; private set; }
    public string Correo { get; private set; }
    
    public static Usuario Crear(string correo)
    {
        // Lógica de dominio pura
        return new Usuario { Correo = correo };
    }
}
```

## Checklist de Arquitectura Hexagonal

Antes de considerar el código completo, verificar:

### Casos de Uso
- [ ] Existe puerto de entrada (interfaz) en `Core/Aplicacion/Puertos/`
- [ ] El puerto extiende `ICasoDeUso<TSolicitud, TRespuesta>` o `ICasoDeUso<TSolicitud>`
- [ ] Existe implementación en `Core/Aplicacion/CasosDeUso/`
- [ ] La implementación implementa el puerto de entrada
- [ ] Los contratos (DTOs) están en `Core/Aplicacion/Contratos/`
- [ ] El caso de uso usa puertos de salida (repositorios), NO implementaciones concretas

### Repositorios
- [ ] Existe puerto de salida (interfaz) en `Core/Puertos/` o `Core/Puertos/Salida/`
- [ ] Existe implementación en `Infraestructura/Repositorios/`
- [ ] La implementación implementa el puerto de salida
- [ ] El repositorio está registrado en `Infraestructura/InyeccionDependencias.cs`

### Separación de Capas
- [ ] Core NO depende de Infraestructura
- [ ] Core NO depende de Api
- [ ] Dominio NO depende de Aplicacion
- [ ] Las dependencias siguen el flujo: Api → Core → Infraestructura

### Comunicación entre Microservicios
- [ ] Se usa gRPC (NO HTTP REST) para comunicación inter-servicios
- [ ] Los contratos gRPC están en archivos `.proto`
- [ ] Los clientes gRPC tienen puertos en Core e implementaciones en Infraestructura

### Dominio
- [ ] El dominio NO tiene dependencias de frameworks externos
- [ ] Las entidades contienen solo lógica de negocio pura
- [ ] No hay atributos de infraestructura en el dominio

## Ejemplos Completos

### Ejemplo 1: Caso de Uso Completo

**Puerto de Entrada:**
```csharp
// Core/Aplicacion/Puertos/ICrearUsuarioCasoDeUso.cs
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Usuarios.Core.Usuario.Aplicacion.Contratos;

namespace SaludSa.Usuarios.Core.Usuario.Aplicacion.Puertos;

/// <summary>
/// Puerto de entrada para crear un usuario
/// </summary>
public interface ICrearUsuarioCasoDeUso : ICasoDeUso<CrearUsuarioRequest, CrearUsuarioRespuesta>
{
}
```

**Implementación:**
```csharp
// Core/Aplicacion/CasosDeUso/CrearUsuarioCasoDeUso.cs
using SaludSa.Usuarios.Core.Usuario.Aplicacion.Contratos;
using SaludSa.Usuarios.Core.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Core.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Core.Usuario.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para crear un nuevo usuario
/// </summary>
public class CrearUsuarioCasoDeUso : ICrearUsuarioCasoDeUso
{
    private readonly IUsuarioRepositorio _usuarioRepositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public CrearUsuarioCasoDeUso(
        IUsuarioRepositorio usuarioRepositorio,
        ILoggerPort loggerEventGrid)
    {
        _usuarioRepositorio = usuarioRepositorio ?? throw new ArgumentNullException(nameof(usuarioRepositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<CrearUsuarioRespuesta> EjecutarAsync(
        CrearUsuarioRequest solicitud,
        CancellationToken cancellationToken = default)
    {
        var usuario = Usuario.Crear(solicitud.Correo, solicitud.Nombre);
        var usuarioCreado = await _usuarioRepositorio.CrearAsync(usuario, cancellationToken);
        
        return new CrearUsuarioRespuesta
        {
            IdUsuario = usuarioCreado.IdUsuario,
            Correo = usuarioCreado.Correo
        };
    }
}
```

### Ejemplo 2: Repositorio Completo

**Puerto de Salida:**
```csharp
// Core/Puertos/IRepositorioUsuario.cs
using SaludSa.Usuarios.Core.Usuario.Dominio.Entidades;

namespace SaludSa.Usuarios.Core.Puertos;

/// <summary>
/// Puerto de salida para acceso a datos de usuarios
/// </summary>
public interface IUsuarioRepositorio
{
    Task<Usuario> CrearAsync(Usuario usuario, CancellationToken cancellationToken = default);
    Task<Usuario?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default);
}
```

**Implementación:**
```csharp
// Infraestructura/Repositorios/UsuarioRepositorio.cs
using Microsoft.EntityFrameworkCore;
using SaludSa.Usuarios.Core.Puertos;
using SaludSa.Usuarios.Core.Usuario.Dominio.Entidades;
using SaludSa.Usuarios.Infraestructura.Data;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Usuarios.Infraestructura.Repositorios;

/// <summary>
/// Implementación del repositorio de usuarios usando Entity Framework Core
/// </summary>
public class UsuarioRepositorio : IUsuarioRepositorio
{
    private readonly UsuarioContextoDb _contexto;
    private readonly ILoggerPort _loggerEventGrid;

    public UsuarioRepositorio(
        UsuarioContextoDb contexto,
        ILoggerPort loggerEventGrid)
    {
        _contexto = contexto ?? throw new ArgumentNullException(nameof(contexto));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<Usuario> CrearAsync(Usuario usuario, CancellationToken cancellationToken = default)
    {
        _contexto.Usuarios.Add(usuario);
        await _contexto.SaveChangesAsync(cancellationToken);
        return usuario;
    }

    public async Task<Usuario?> ObtenerPorIdAsync(Guid idUsuario, CancellationToken cancellationToken = default)
    {
        return await _contexto.Usuarios
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario, cancellationToken);
    }
}
```

**Registro:**
```csharp
// Infraestructura/InyeccionDependencias.cs
services.AddScoped<IUsuarioRepositorio, UsuarioRepositorio>();
services.AddScoped<ICrearUsuarioCasoDeUso, CrearUsuarioCasoDeUso>();
```

## Notas Importantes

- **Nunca crear casos de uso sin puerto de entrada**: Siempre definir la interfaz primero
- **Nunca crear repositorios sin puerto de salida**: Siempre definir la interfaz primero
- **El dominio es independiente**: No debe conocer frameworks ni tecnologías externas
- **gRPC para comunicación**: Siempre usar gRPC entre microservicios, nunca HTTP REST
- **Validar antes de crear**: Siempre validar los gRPC existentes antes de implementar uno nuevo
