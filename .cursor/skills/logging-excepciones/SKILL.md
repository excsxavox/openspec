---
name: logging-excepciones
description: Aplica automáticamente el patrón de logging estándar del proyecto. Elimina ILogger<T> de archivos que no sean pruebas unitarias, usa solo ILoggerPort para logging de excepciones con formato (mensaje, excepcion), y reemplaza throw; con excepciones de dominio apropiadas. Se aplica siempre que se genere o modifique código que no sea pruebas unitarias.
---

# Patrón de Logging para Excepciones

## Instrucciones Generales

**OBLIGATORIO**: Al generar o modificar código que NO sea pruebas unitarias, SIEMPRE seguir este patrón de logging para mantener consistencia y cumplir con los estándares del proyecto.

## Reglas Estrictas

### 1. Eliminación de ILogger<T>

**NUNCA usar `ILogger<T>` o `ILogger` en archivos que NO sean pruebas unitarias.**

**❌ Incorrecto:**
```csharp
using Microsoft.Extensions.Logging;

public class UsuarioServicio
{
    private readonly ILogger<UsuarioServicio> _logger;  // ❌ NO usar
    
    public UsuarioServicio(ILogger<UsuarioServicio> logger)
    {
        _logger = logger;
    }
}
```

**✅ Correcto:**
```csharp
using SaludSa.Compartido.Logging.Abstractions;

public class UsuarioServicio
{
    private readonly ILoggerPort _loggerEventGrid;  // ✅ Usar solo ILoggerPort
    
    public UsuarioServicio(ILoggerPort loggerEventGrid)
    {
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }
}
```

### 2. Logging Solo para Excepciones

**SOLO loguear excepciones. NO loguear información, warnings, debug, trace, etc.**

**❌ Incorrecto:**
```csharp
public async Task<Usuario> ObtenerUsuarioAsync(Guid id)
{
    _loggerEventGrid.Info("Obteniendo usuario");  // ❌ NO loguear información
    _loggerEventGrid.Warning("Usuario no encontrado");  // ❌ NO loguear warnings
    
    var usuario = await _repositorio.ObtenerAsync(id);
    
    if (usuario == null)
    {
        _loggerEventGrid.Warning("Usuario no encontrado");  // ❌ NO loguear warnings
        throw new EntidadNoEncontradaException("Usuario no encontrado");
    }
    
    return usuario;
}
```

**✅ Correcto:**
```csharp
public async Task<Usuario> ObtenerUsuarioAsync(Guid id)
{
    try
    {
        var usuario = await _repositorio.ObtenerAsync(id);
        
        if (usuario == null)
        {
            throw new EntidadNoEncontradaException("Usuario no encontrado");
        }
        
        return usuario;
    }
    catch (EntidadNoEncontradaException ex)
    {
        _loggerEventGrid.Error("Error al obtener usuario", ex);  // ✅ Solo en catch
        throw;
    }
    catch (Exception ex)
    {
        _loggerEventGrid.Error("Error inesperado al obtener usuario", ex);  // ✅ Solo en catch
        throw;
    }
}
```

### 3. Formato de Logging

**SIEMPRE usar el formato: `_loggerEventGrid.Error(mensaje, excepcion)`**

**NO usar parámetros adicionales, diccionarios, o placeholders.**

**❌ Incorrecto:**
```csharp
catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario: {Mensaje}", ex.Message);  // ❌ NO usar placeholders
    _loggerEventGrid.Error("Error al procesar usuario", ex, new Dictionary<string, string> { ... });  // ❌ NO usar diccionario
    _loggerEventGrid.Error("Error al procesar usuario", ex, "parametro1", "parametro2");  // ❌ NO usar parámetros adicionales
}
```

**✅ Correcto:**
```csharp
catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);  // ✅ Formato correcto
    throw;
}
```

### 4. Manejo de Excepciones - Reemplazar throw;

**NUNCA usar `throw;` sin envolver en una excepción de dominio apropiada.**

**Usar excepciones de dominio de `SaludSa.Compartido.Dominio.Excepciones`:**
- `ErrorOperacionException`: Para errores de infraestructura, comunicación con servicios externos, etc.
- `EntidadNoEncontradaException`: Cuando una entidad no se encuentra
- `EntidadYaExisteException`: Cuando se intenta crear una entidad que ya existe
- `ValidacionDominioException`: Para errores de validación de dominio
- `DominioException`: Para otros errores de dominio

**❌ Incorrecto:**
```csharp
catch (InvalidOperationException ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);
    throw;  // ❌ NO usar throw; directamente
}

catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);
    throw;  // ❌ NO usar throw; directamente
}
```

**✅ Correcto:**
```csharp
using SaludSa.Compartido.Dominio.Excepciones;

catch (InvalidOperationException ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);
    throw new ErrorOperacionException("Error al procesar el usuario", ex);  // ✅ Envolver en excepción de dominio
}

catch (Exception ex)
{
    _loggerEventGrid.Error("Error al procesar usuario", ex);
    throw new ErrorOperacionException("Error inesperado al procesar el usuario", ex);  // ✅ Envolver en excepción de dominio
}
```

### 5. Excepciones Específicas vs Genéricas

**Capturar excepciones específicas primero, luego genéricas.**

**✅ Correcto:**
```csharp
try
{
    // código que puede lanzar excepciones
}
catch (EntidadNoEncontradaException ex)
{
    _loggerEventGrid.Error("Usuario no encontrado", ex);
    throw;  // ✅ OK si es excepción de dominio
}
catch (InvalidOperationException ex)
{
    _loggerEventGrid.Error("Error de operación", ex);
    throw new ErrorOperacionException("Error al realizar la operación", ex);  // ✅ Envolver
}
catch (Exception ex)
{
    _loggerEventGrid.Error("Error inesperado", ex);
    throw new ErrorOperacionException("Error inesperado al procesar la solicitud", ex);  // ✅ Envolver
}
```

## Ejemplos Completos

### Controlador

**✅ Correcto:**
```csharp
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;

public class UsuarioControlador : ControllerBase
{
    private readonly CasosDeUsoUsuario _casosDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    public UsuarioControlador(
        CasosDeUsoUsuario casosDeUso,
        ILoggerPort loggerEventGrid)
    {
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> ObtenerUsuario(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var resultado = await _casosDeUso.ObtenerUsuario.EjecutarAsync(id, cancellationToken);
            return this.Ok(resultado, "Usuario obtenido exitosamente");
        }
        catch (EntidadNoEncontradaException ex)
        {
            _loggerEventGrid.Error("Usuario no encontrado", ex);
            return this.NotFound("Usuario no encontrado", new List<string> { ex.Message });
        }
        catch (ErrorOperacionException ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario", ex);
            return this.ErrorDesdeExcepcion(ex, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario", ex);
            return this.ErrorDesdeExcepcion(ex, "Error al obtener el usuario");
        }
    }
}
```

### Caso de Uso

**✅ Correcto:**
```csharp
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;

public class ObtenerUsuarioCasoDeUso
{
    private readonly IRepositorioUsuario _repositorio;
    private readonly ILoggerPort _loggerEventGrid;

    public ObtenerUsuarioCasoDeUso(
        IRepositorioUsuario repositorio,
        ILoggerPort loggerEventGrid)
    {
        _repositorio = repositorio ?? throw new ArgumentNullException(nameof(repositorio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<UsuarioDto> EjecutarAsync(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var usuario = await _repositorio.ObtenerPorIdAsync(id, cancellationToken);
            
            if (usuario == null)
            {
                throw new EntidadNoEncontradaException($"Usuario con ID {id} no encontrado");
            }
            
            return MapearADto(usuario);
        }
        catch (EntidadNoEncontradaException)
        {
            throw;  // ✅ OK si es excepción de dominio
        }
        catch (InvalidOperationException ex)
        {
            _loggerEventGrid.Error("Error al obtener usuario", ex);
            throw new ErrorOperacionException("Error al obtener el usuario del repositorio", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener usuario", ex);
            throw new ErrorOperacionException("Error inesperado al obtener el usuario", ex);
        }
    }

    private static UsuarioDto MapearADto(Usuario usuario)
    {
        return new UsuarioDto
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre
        };
    }
}
```

### Servicio de Infraestructura (gRPC, HTTP, etc.)

**✅ Correcto:**
```csharp
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Dominio.Excepciones;
using Grpc.Core;

public class ClienteGrpcMenu : IServicioMenuExterno
{
    private readonly MenuGrpc.MenuGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public ClienteGrpcMenu(
        MenuGrpc.MenuGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    public async Task<List<ComponenteMenuVO>> ObtenerComponentesAsync(
        List<Guid> idsComponentes,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // llamada gRPC
            var respuesta = await _cliente.ObtenerComponentesAsync(request, cancellationToken: cancellationToken);
            return MapearAVO(respuesta);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error("Error al comunicarse con menu-api vía gRPC", ex);
            throw new InvalidOperationException("Error al obtener componentes del servicio de menú", ex);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error("Error inesperado al obtener componentes del servicio de menú", ex);
            throw new InvalidOperationException("Error inesperado al obtener componentes del servicio de menú", ex);
        }
    }
}
```

## Excepciones: Pruebas Unitarias

**En archivos de pruebas unitarias, SÍ se puede usar `ILogger<T>` para mockear.**

**✅ Correcto en pruebas:**
```csharp
using Moq;
using Microsoft.Extensions.Logging;

public class UsuarioServicioPruebasUnitarias
{
    private readonly Mock<ILogger<UsuarioServicio>> _mockLogger;  // ✅ OK en pruebas
    private readonly Mock<ILoggerPort> _mockLoggerEventGrid;  // ✅ También OK en pruebas
    
    public UsuarioServicioPruebasUnitarias()
    {
        _mockLogger = new Mock<ILogger<UsuarioServicio>>();
        _mockLoggerEventGrid = new Mock<ILoggerPort>();
    }
}
```

## Checklist de Cumplimiento

Antes de considerar el código completo, verificar:

### Logging
- [ ] NO se usa `ILogger<T>` en archivos que NO sean pruebas unitarias
- [ ] Se usa solo `ILoggerPort _loggerEventGrid` para logging
- [ ] Solo se loguean excepciones (no información, warnings, debug, etc.)
- [ ] El formato es siempre `_loggerEventGrid.Error(mensaje, excepcion)` sin parámetros adicionales
- [ ] Se importa `using SaludSa.Compartido.Logging.Abstractions;`

### Manejo de Excepciones
- [ ] NO se usa `throw;` sin envolver en excepción de dominio
- [ ] Las excepciones de infraestructura se envuelven en `ErrorOperacionException`
- [ ] Las excepciones genéricas se envuelven en `ErrorOperacionException`
- [ ] Las excepciones de dominio (`EntidadNoEncontradaException`, etc.) pueden usar `throw;` directamente
- [ ] Se importa `using SaludSa.Compartido.Dominio.Excepciones;`

### Estructura
- [ ] Los bloques catch están ordenados: específicos primero, genéricos al final
- [ ] Cada catch que no sea excepción de dominio loguea y envuelve la excepción
- [ ] El constructor valida que `loggerEventGrid` no sea null

## Notas Importantes

- **Pruebas Unitarias**: Esta skill NO se aplica a archivos de pruebas unitarias. En pruebas, se puede usar `ILogger<T>` para mockear.
- **Prioridad**: Si hay conflicto con otras reglas, esta skill tiene prioridad para archivos que NO sean pruebas unitarias.
- **Revisión**: Siempre revisar el código generado contra este checklist antes de considerarlo completo.
