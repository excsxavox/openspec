---
name: retorno-lista-concreto
description: Al devolver una colección que se construye como List<T> en el método, declarar el tipo de retorno como List<T> en lugar de IReadOnlyList<T> para mejor rendimiento. Se aplica al generar o modificar métodos que instancian y devuelven una lista.
---

# Retorno de List concreto en lugar de IReadOnlyList

## Regla

Cuando un método **construye y devuelve** una lista (por ejemplo con `new List<T>()` y `.Add()`), declarar el tipo de retorno como **`List<T>`** en lugar de **`IReadOnlyList<T>`** para mejorar el rendimiento.

- Evita la indirección por interfaz cuando el llamador solo necesita iterar o indexar.
- SonarQube y analizadores pueden marcar como preferible devolver el tipo concreto cuando ya se está creando una lista.

## Cuándo aplicar

- Métodos **privados o internos** que crean una lista y la devuelven: usar `List<T>` como tipo de retorno.
- Métodos que hacen `var lista = new List<T>(); ... return lista;`: el tipo de retorno debe ser `List<T>`.

## Cuándo no cambiar

- **Interfaces públicas (puertos)**: si el contrato del puerto exige `IReadOnlyList<T>` o `IReadOnlyCollection<T>`, la firma del puerto se mantiene; la implementación puede seguir devolviendo `List<T>` porque `List<T>` implementa `IReadOnlyList<T>`.
- Métodos que solo **devuelven** una lista que reciben o que ya es de otro tipo (por ejemplo devolver un array o un resultado de LINQ): mantener el tipo que tenga sentido para la abstracción (por ejemplo `IReadOnlyList<T>` en la API pública).

## Ejemplo

**❌ Evitar (método que construye la lista):**
```csharp
private static IReadOnlyList<IReadOnlyDictionary<string, object?>> ConvertirArrayJsonAListaDeDiccionarios(JsonElement arrayElement)
{
    var lista = new List<IReadOnlyDictionary<string, object?>>();
    foreach (var elemento in arrayElement.EnumerateArray())
    {
        // ...
        lista.Add(dict);
    }
    return lista;
}
```

**✅ Correcto:**
```csharp
private static List<IReadOnlyDictionary<string, object?>> ConvertirArrayJsonAListaDeDiccionarios(JsonElement arrayElement)
{
    var lista = new List<IReadOnlyDictionary<string, object?>>();
    foreach (var elemento in arrayElement.EnumerateArray())
    {
        // ...
        lista.Add(dict);
    }
    return lista;
}
```

El llamador que necesita `IReadOnlyList<T>` sigue recibiendo un tipo compatible, ya que `List<T>` implementa `IReadOnlyList<T>`.

## Parámetros

Para el criterio análogo en **argumentos** de métodos internos, ver el skill `parametros-lista-concreto`.
