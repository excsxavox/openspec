---
name: parametros-lista-concreto
description: En métodos privados o internos de rutas calientes, preferir parámetros List<T> en lugar de IReadOnlyList<T> cuando todos los llamadores ya tienen List<T> y se pasa a APIs que aceptan IReadOnlyCollection. Complementa retorno-lista-concreto. Aplica al generar o modificar repositorios, servicios y helpers en SaludSA.
---

# Parámetros `List<T>` en rutas internas

## Regla

Si un método **privado o interno**:

1. Solo es llamado con **`List<T>`** (o puede exigirse sin romper el diseño), y  
2. El parámetro se reenvía a métodos que aceptan **`IReadOnlyCollection<T>`** / **`IEnumerable<T>`**,

entonces la firma puede usar **`List<T>`** en lugar de **`IReadOnlyList<T>`** para evitar indirección y alinear el tipo con el origen real de los datos.

## Cuándo aplicar

- `Recolectar*` / `Filtrar*` / pasos de pipeline donde el llamador hace `await ...ToListAsync()` o `Resolver...Async` que devuelve `List<T>`.

## Cuándo no aplicar

- **Puertos públicos** (`interface` en Core), DTOs de API y contratos gRPC: mantener **`IReadOnlyList<T>`**, **`IReadOnlyCollection<T>`** o tipos del contrato generado.
- Si hay **múltiples llamadores** con tipos distintos (`array`, `ImmutableList`, etc.) y no conviene estandarizar: conservar la abstracción más amplia que tenga sentido.

## Relación

- **`retorno-lista-concreto`**: mismo criterio de rendimiento/claridad, aplicado al **valor de retorno**.
- **`parametros-lista-concreto`**: aplicado a **parámetros** de métodos internos.

## Ejemplo

**Preferible (llamador ya tiene `List<Guid>`):**

```csharp
private async Task<List<Fila>> ProcesarAsync(List<Guid> idsLugar, ...)
{
    await _repositorio.BuscarAsync(idsLugar, ...); // acepta IReadOnlyCollection<Guid>
}
```

**Evitar** si siempre existe una `List<Guid>` intermedia y la firma fuerza solo lectura sin beneficio:

```csharp
private async Task<List<Fila>> ProcesarAsync(IReadOnlyList<Guid> idsLugar, ...)
```
