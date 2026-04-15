---
name: excepciones-sin-catch-when
description: >-
  Prohíbe usar filtros `when` en bloques `catch` de C# (p. ej. `catch (Exception ex) when (...)`)
  al generar o modificar código, salvo que el usuario lo pida explícitamente. Prefiere varios
  `catch` ordenados de más específico a más genérico. Se aplica al escribir manejo de excepciones
  en repositorios, casos de uso, servicios y controladores que no sean pruebas unitarias.
---

# Excepciones: no usar `catch` con `when` (salvo petición explícita)

## Regla

**No usar** filtros de excepción con `when` en `catch` para excluir tipos o condiciones, **a menos que el usuario lo solicite de forma explícita**.

**Usar en su lugar** varios bloques `catch` en orden: primero las excepciones que deben propagarse o tratarse aparte, luego el manejo genérico.

## Motivo

- El orden de los `catch` es explícito y fácil de revisar en code review.
- Evita patrones como `catch (Exception ex) when (ex is not A && ex is not B)` que duplican lógica de tipos y son menos idiomáticos en este proyecto.

## Incorrecto (sin que el usuario pida `when`)

```csharp
catch (Exception ex) when (ex is not OperationCanceledException
                          && ex is not InvalidOperationException
                          && ex is not ErrorOperacionException)
{
    _loggerPort.Error("Error al consultar incentivos puntos", ex);
    throw new ErrorOperacionException("...", ex);
}
```

## Correcto

```csharp
catch (OperationCanceledException)
{
    throw;
}
catch (InvalidOperationException)
{
    throw;
}
catch (ErrorOperacionException)
{
    throw;
}
catch (Exception ex)
{
    _loggerPort.Error("Error al consultar incentivos puntos", ex);
    throw new ErrorOperacionException("...", ex);
}
```

Si algún tipo debe loguearse o envolverse antes de relanzar, usar el cuerpo correspondiente en ese `catch` en lugar de dejarlo solo con `throw;`.

## Excepción a la regla

Si el usuario escribe que quiere **`when`**, un **filtro de excepción**, o **exception filter**, entonces sí se puede usar `catch (...) when (...)`.

## Alcance

- Aplica a código de producción (no pruebas unitarias), salvo que el usuario indique lo contrario.
- Complementa `excepciones-dominio-no-throw-bare` y `logging-excepciones`: el orden de `catch` no sustituye loguear y envolver en excepciones de dominio donde corresponda.
