---
name: catch-siempre-loguear
description: Los bloques catch nunca deben quedar sin control: como mínimo se debe loguear la excepción con ILoggerPort.Error. Los catch vacíos o que solo tienen comentario están prohibidos. Se aplica siempre que se genere o modifique código que no sea pruebas unitarias.
---

# Catch Siempre con Logging

## Regla General

**OBLIGATORIO**: Todo bloque `catch` debe hacer algo con la excepción. **Nunca** dejar un `catch` vacío ni solo con un comentario. Como mínimo, **loguear la excepción** para poder diagnosticar en producción.

## Por qué

- Un `catch` vacío o sin logging oculta fallos y dificulta el diagnóstico.
- Si se traga la excepción sin registro, no hay forma de saber qué falló ni cuándo.
- SonarQube y buenas prácticas marcan como problema los bloques catch que no usan la excepción.

## Qué hacer en cada catch

1. **Como mínimo**: Loguear con `ILoggerPort.Error(mensaje, ex)` (o la firma con diccionario si el proyecto lo usa).
2. **Si se re-lanza**: Loguear y luego `throw` o envolver en excepción de dominio y lanzar.
3. **Si se recupera** (por ejemplo, devolver valor por defecto): Loguear la excepción y luego continuar con el fallback.

## Uso del logger en el proyecto

- Usar **ILoggerPort** (no ILogger&lt;T&gt;) en código que no sea pruebas unitarias.
- Formato típico: `_logger.Error("Mensaje descriptivo del contexto del error", ex);`

## Ejemplos

### ❌ Incorrecto (catch vacío o sin usar la excepción)

```csharp
catch
{
    // si falla el parseo, devolver original
}

catch (Exception ex)
{
    // ignorar
}

catch (JsonException)
{
    return valorPorDefecto;  // excepción no logueada
}
```

### ✅ Correcto (siempre loguear)

```csharp
catch (Exception ex)
{
    _logger.Error("[Contexto] Error al parsear respuesta JSON; se devuelve valor por defecto.", ex);
    return responseJson;
}

catch (JsonException ex)
{
    _logger.Error("Error al deserializar respuesta del servicio externo", ex);
    throw new ErrorOperacionException("No se pudo interpretar la respuesta", ex);
}
```

## Resumen

- **Nunca** `catch { }` ni `catch (Exception) { // comentario }`.
- **Siempre** capturar la excepción en una variable (`ex`) y pasarla a `_logger.Error(mensaje, ex)` como mínimo.
- En pruebas unitarias se puede hacer catch sin log (no hay ILoggerPort real) si el test verifica el comportamiento; en código de producción/app, siempre loguear.
