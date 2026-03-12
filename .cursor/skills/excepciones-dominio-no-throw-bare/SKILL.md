---
name: excepciones-dominio-no-throw-bare
description: En bloques catch no usar nunca throw; a secas. Siempre lanzar una excepción de dominio de SaludSa.Compartido.Dominio.Excepciones, envolviendo la excepción original cuando aplique. Se aplica siempre que se genere o modifique código que no sea pruebas unitarias.
---

# No usar throw; — Usar excepciones de dominio

## Regla general

**Prohibido**: En un `catch`, usar `throw;` sin envolver en una excepción de dominio.

**Obligatorio**: Tras loguear (si aplica), lanzar una excepción de dominio que describa el fallo y, cuando tenga sentido, reciba la excepción interna (`innerException`).

## Excepciones de dominio disponibles

Definidas en `SaludSa.Compartido.Dominio.Excepciones` (ver `ExcepcionDominio.cs`):

| Excepción | Uso |
|-----------|-----|
| **ErrorOperacionException** | Errores de infraestructura: base de datos, HTTP, gRPC, servicios externos, etc. |
| **EntidadNoEncontradaException** | La entidad no existe (ej. por id). |
| **EntidadYaExisteException** | La entidad ya existe (ej. duplicado). |
| **ValidacionDominioException** | Reglas de negocio o validaciones de dominio. |
| **UsuarioNoEncontradoException** | Usuario no encontrado (por correo o id). |
| **UsuarioNoExisteEnTenantException** | Usuario no existe en el tenant. |
| **PermisoNegadoException** | Acceso denegado por permisos. |
| **UsuarioBloqueadoException** | Usuario bloqueado. |
| **AutenticacionFallidaException** | Fallo de autenticación. |
| **DominioException** | Base abstracta; usar las derivadas anteriores. |

## Patrón en repositorios e infraestructura

En acceso a datos o servicios externos, tras loguear, lanzar **ErrorOperacionException** con mensaje y excepción interna:

```csharp
using SaludSa.Compartido.Dominio.Excepciones;

catch (Exception ex)
{
    _loggerPort.Error("Error al obtener parametrización de incentivo por código", ex);
    throw new ErrorOperacionException("Error al obtener parametrización de incentivo por código", ex);
}
```

## Ejemplos

### Incorrecto

```csharp
catch (Exception ex)
{
    _logger.Error("Error al guardar", ex);
    throw;  // No usar throw; a secas
}
```

### Correcto

```csharp
catch (Exception ex)
{
    _loggerPort.Error("Error al guardar en base de datos", ex);
    throw new ErrorOperacionException("Error al guardar en base de datos", ex);
}
```

### Re-lanzar excepciones que ya son de dominio

Si capturas una excepción de dominio (ej. `ErrorOperacionException`), puedes hacer `throw;` para no duplicar el tipo, o envolver si cambias el mensaje. No es obligatorio envolver de nuevo.

```csharp
catch (ErrorOperacionException)
{
    throw;  // Ya es de dominio, se puede re-lanzar
}
```

## Resumen

- **Nunca** terminar un `catch` con solo `throw;` cuando la excepción capturada es genérica (`Exception`) o de infraestructura.
- **Siempre** lanzar una excepción de dominio (normalmente **ErrorOperacionException** en repositorios/servicios externos) con mensaje claro y, si aplica, con la excepción interna.
- **Using**: `using SaludSa.Compartido.Dominio.Excepciones;`
