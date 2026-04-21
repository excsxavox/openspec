---
name: try-catch-unico-por-metodo
description: >-
  Un método solo debe tener como máximo un bloque try-catch; prohibidos try-catch anidados o varios try-catch en el mismo método.
  Extraer recuperación de errores a métodos auxiliares con un único try-catch cada uno.
  Aplica al generar o modificar código en C# (casos de uso, servicios, repositorios, adaptadores) salvo pruebas unitarias.
---

# Un solo try-catch por método

## Regla

- **No** anidar `try { try { } catch {} } catch {}`.
- **No** colocar varios bloques `try/catch` seguidos en el **mismo** método (p. ej. uno para leer y otro para guardar).
- **Sí** dividir en **funciones pequeñas**: cada una encapsula **como mucho un** `try/catch` alrededor de una operación coherente (lectura Redis, deserialización, escritura Redis, etc.).
- El método orquestador llama a esos auxiliares y **no lleva** `try/catch`, o solo uno si el flujo completo debe capturarse en un solo punto (caso excepcional y justificado).

## Patrón recomendado

```csharp
// Orquestador sin anidamiento
private async Task<TResult> EjecutarConCacheAsync(...)
{
    if (!UsarCache) return await ObtenerFuenteAsync(...);

    var clave = ConstruirClave(...);
    var json = await ObtenerCadenaCacheSeguroAsync(clave, ct);
    if (!string.IsNullOrEmpty(json))
    {
        var desdeCache = DeserializarSeguro<T>(json, clave);
        if (desdeCache != null) return desdeCache;
    }

    var resultado = await ObtenerFuenteAsync(...);
    await GuardarEnCacheSeguroAsync(clave, resultado, ttl, ct);
    return resultado;
}

// Cada auxiliar: un único try-catch
private async Task<string?> ObtenerCadenaCacheSeguroAsync(string clave, CancellationToken ct)
{
    try { ... }
    catch (Exception ex) { _logger.Error(...); return null; }
}
```

## Relación con otras reglas del proyecto

- No usar `catch (Exception ex) when (...)` salvo petición explícita del usuario (skill `excepciones-sin-catch-when`).
- Registrar errores con `ILoggerPort` y excepciones de dominio según convención SaludSa.

## Cuándo no aplica

- Pruebas unitarias donde claridad local importa más.
- Código generado por herramientas externas que no conviene editar.
